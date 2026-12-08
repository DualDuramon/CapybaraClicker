# 이슈 1. 직접 타격으로 피버 게이지 채우기

> 기준 문서: [issues.md](issues.md), [prd.md](prd.md)

## 시그니처

### 파일 자리

| 타입 | 구성 요소 | 파일 |
| --- | --- | --- |
| `FeverConfig` | 인게임 기획 값 | `Assets/01_Scripts/Ingame/Fever/FeverConfig.cs` |
| `IReadOnlyFeverState` | 인게임 상태 읽기 | `Assets/01_Scripts/Ingame/Fever/IReadOnlyFeverState.cs` |
| `FeverState` | 인게임 상태와 규칙 | `Assets/01_Scripts/Ingame/Fever/FeverState.cs` |
| `FeverController` | 인게임 씬 컴포넌트 | `Assets/01_Scripts/Ingame/Fever/FeverController.cs` |
| `Capybara` | 기존 인게임 타격 컴포넌트 | `Assets/01_Scripts/Ingame/Capybara/Capybara.cs` |
| `UI_FeverGauge` | HUD 표시 컴포넌트 | `Assets/01_Scripts/UI/Fever/UI_FeverGauge.cs` |

`Assets/07_Data/FeverConfig.asset`에 30회·10초·2배를 넣는다. `FeverController`는 `GameScene`의 `Game` 묶음, `UI_FeverGauge`는 기존 `HUD/UI_FeverGauge` 인스턴스에 연결한다. `FeverState`는 Unity 시간에 의존하지 않는 일반 C# 클래스다. 이슈 1에서는 29회까지 충전하고, 다음 직접 타격에서 발동하는 규칙은 이슈 2에서 추가한다.

### 선언

```csharp
// Inspector에서 받는 피버 기획 값을 검증한다.
public sealed class FeverConfig : ScriptableObject
{
    [SerializeField] private int _requiredHits;
    [SerializeField] private double _durationSeconds;
    [SerializeField] private double _damageMultiplier;

    public int RequiredHits { get; }
    public double DurationSeconds { get; }
    public double DamageMultiplier { get; }
    public bool IsValid { get; }

    private void OnValidate();
}
```

```csharp
// HUD에 현재 충전 상태를 읽기 전용으로 제공한다.
public interface IReadOnlyFeverState
{
    int ChargedHits { get; }
    double ChargeRatio { get; }
}
```

```csharp
// 직접 타격 횟수를 기록하고 충전 비율을 계산한다.
public sealed class FeverState : IReadOnlyFeverState
{
    private readonly int _requiredHits;
    private int _chargedHits;

    public FeverState(int requiredHits);
    public int ChargedHits { get; }
    public double ChargeRatio { get; }
    public bool TryCharge(ClickType clickType);
}
```

```csharp
// 씬에서 피버 상태를 초기화하고 충전 변경을 알린다.
public sealed class FeverController : MonoBehaviour
{
    [SerializeField] private FeverConfig _config;
    private FeverState _state;

    public IReadOnlyFeverState State { get; }
    public event Action OnFeverChanged;

    private void Awake();
    public bool TryCharge(ClickType clickType);
}
```

```csharp
// 기존 타격 흐름에 피버 충전을 연결한다.
public class Capybara : MonoBehaviour
{
    [SerializeField] private FeverController _feverController;

    public void Hit(ClickInfo info);
}
```

위 선언에는 `Capybara`의 기존 필드 중 이번에 변경하는 부분만 표시했다. 기존 `_hitFeedback` 연결과 골드 지급 경로를 유지한다.

```csharp
// 기존 HUD 프리팹에 충전 비율과 배너 초기 상태를 표시한다.
public sealed class UI_FeverGauge : MonoBehaviour
{
    [SerializeField] private FeverController _feverController;
    [SerializeField] private Image _fill;
    [SerializeField] private TextMeshProUGUI _percent;
    [SerializeField] private GameObject _banner;

    private void Start();
    private void OnDestroy();
    private void Refresh();
}
```

### 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `FeverConfig.IsValid` | 발동 횟수가 0 이하 | `false` |
| `FeverConfig.IsValid` | 지속 시간이 0 이하이거나 유한하지 않음 | `false` |
| `FeverConfig.IsValid` | 대미지 배율이 1 이하이거나 유한하지 않음 | `false` |
| `FeverState` 생성자 | `requiredHits`가 0 이하 | `ArgumentOutOfRangeException` |
| `FeverState.TryCharge` | 자동 타격 또는 정의되지 않은 타격 종류 | `false`를 반환하고 충전 횟수를 유지한다. |
| `FeverState.TryCharge` | 이슈 1의 충전 상한에 도달 | `false`를 반환하고 충전 횟수를 유지한다. 30회 설정의 상한은 29회다. |
| `FeverController.Awake` 및 `TryCharge` | 에셋 누락 또는 설정 오류 | 초기화 시 개발용 오류를 기록한다. `State`는 비어 있고 `TryCharge`는 `false`를 반환한다. HUD는 `0%`이며 기본 타격은 계속 동작한다. |
| `Capybara.Hit` | 피버 컨트롤러 참조 누락 | 기본 대미지에 따른 골드 지급과 피격 연출을 계속 실행한다. |

씬 수명에 의존하는 `FeverController`, `Capybara`와 `UI_FeverGauge`는 Play로 확인한다. 피버 컨트롤러 참조 누락은 기본 타격을 유지하는지 Play에서 추가로 점검할 수 있다.

## Play로 확인

- Given 기획 에셋이 연결되어 있고 로그인 후 `GameScene`에 진입한 상태, When HUD의 `UI_FeverGauge`를 확인한다, Then `Gauge/Fill`은 비어 있고 `Gauge/Percent`는 `0%`이며 `Banner`는 숨겨져 있다.
- Given 충전량이 0회인 상태, When 카피바라를 처음 직접 타격한다, Then `Gauge/Fill`은 전체의 1/30만큼 차고 `Gauge/Percent`는 `3%`이며 `Banner`는 숨겨져 있다.
- Given 직접 타격을 28회 한 상태, When 카피바라를 한 번 더 직접 타격한다, Then `Gauge/Percent`는 `96%`이며 `Banner`는 숨겨져 있다.
- Given 일부 충전된 상태, When 카피바라를 빗맞히거나 오리만 자동 타격하거나 클릭을 쉬었다, Then `Gauge/Fill`과 `Gauge/Percent`가 유지된다.
- Given 기획 에셋을 연결하지 않은 상태, When `GameScene`에서 직접 타격한다, Then Console에 설정 오류가 기록되고 `Gauge/Percent`는 `0%`이며 기본 대미지 숫자와 골드 지급을 확인할 수 있다.

## 테스트 시나리오

### 정상

- [ ] [정상] `FeverConfig.RequiredHits` — 발동 횟수 필드에 30을 넣으면 30을 읽는다.
- [ ] [정상] `FeverConfig.DurationSeconds` — 지속 시간 필드에 10초를 넣으면 10초를 읽는다.
- [ ] [정상] `FeverConfig.DamageMultiplier` — 대미지 배율 필드에 2를 넣으면 2를 읽는다.
- [ ] [정상] `FeverConfig.IsValid` — 발동 30회·지속 10초·배율 2를 설정하면 `true`다.
- [ ] [정상] `FeverState` 생성자 — 발동 횟수 30으로 생성하면 충전량 0회에서 시작한다.
- [ ] [정상] `FeverState.TryCharge` — 충전량 0회에서 `ClickType.Manual`을 처리하면 `true`를 반환한다.
- [ ] [정상] `FeverState.ChargedHits` — 충전량 0회에서 직접 타격 1회를 처리한 뒤 `IReadOnlyFeverState`로 읽으면 1회다.
- [ ] [정상] `FeverState.ChargeRatio` — 발동 횟수 30회에서 첫 직접 타격을 처리한 뒤 `IReadOnlyFeverState`로 읽으면 1/30이다.
- [ ] [정상] `FeverState.ChargedHits` — 직접 타격 1회 뒤 추가 타격 호출 없이 값을 다시 읽으면 1회가 유지된다.

### 경계

- [ ] [경계] `FeverState.ChargeRatio` — 발동 횟수 30회이고 타격 전이면 비율은 0이다.
- [ ] [경계] `FeverState.TryCharge` — 발동 횟수 30회이고 28회 충전된 상태에서 직접 타격하면 `true`를 반환한다.
- [ ] [경계] `FeverState.ChargedHits` — 발동 횟수 30회이고 28회 충전된 상태에서 직접 타격하면 29회가 된다.
- [ ] [경계] `FeverState.ChargeRatio` — 발동 횟수 30회이고 28회 충전된 상태에서 직접 타격하면 29/30이 된다.
- [ ] [경계] `FeverConfig.IsValid` — 발동 1회·지속 0.5초·배율 1.5는 설정 범위에 포함된다.
- [ ] [경계] `FeverState` 생성자 — 발동 횟수 1로 생성하면 충전량 0회에서 시작한다.

### 예외

- [ ] [예외] `FeverConfig.IsValid` — 발동 0회·지속 10초·배율 2이면 `false`다.
- [ ] [예외] `FeverConfig.IsValid` — 발동 −1회·지속 10초·배율 2이면 `false`다.
- [ ] [예외] `FeverConfig.IsValid` — 발동 30회·지속 0초·배율 2이면 `false`다.
- [ ] [예외] `FeverConfig.IsValid` — 발동 30회·지속 −1초·배율 2이면 `false`다.
- [ ] [예외] `FeverConfig.IsValid` — 다른 값이 정상일 때 지속 시간이 `double.NaN`, `double.PositiveInfinity`, `double.NegativeInfinity`인 각 경우에 `false`다.
- [ ] [예외] `FeverConfig.IsValid` — 발동 30회·지속 10초·배율 1이면 `false`다.
- [ ] [예외] `FeverConfig.IsValid` — 발동 30회·지속 10초·배율 0.5이면 `false`다.
- [ ] [예외] `FeverConfig.IsValid` — 다른 값이 정상일 때 배율이 `double.NaN`, `double.PositiveInfinity`, `double.NegativeInfinity`인 각 경우에 `false`다.
- [ ] [예외] `FeverState` 생성자 — 발동 횟수 0 또는 −1로 생성하면 각 경우에 `ArgumentOutOfRangeException`을 던진다.
- [ ] [예외] `FeverState.TryCharge` — 직접 타격 1회로 충전한 뒤 `ClickType.Auto`를 넘기면 `false`를 반환한다.
- [ ] [예외] `FeverState.ChargedHits` — 직접 타격 1회로 충전한 뒤 `ClickType.Auto`를 넘기면 충전 횟수는 1회다.
- [ ] [예외] `FeverState.TryCharge` — 직접 타격 1회로 충전한 뒤 `(ClickType)99`를 넘기면 `false`를 반환한다.
- [ ] [예외] `FeverState.ChargedHits` — 직접 타격 1회로 충전한 뒤 `(ClickType)99`를 넘기면 충전 횟수는 1회다.
- [ ] [예외] `FeverState.TryCharge` — 발동 횟수 30회이고 29회 충전된 상태에서 직접 타격하면 이슈 1에서는 `false`를 반환한다.
- [ ] [예외] `FeverState.ChargedHits` — 발동 횟수 30회이고 29회 충전된 상태에서 직접 타격하면 이슈 1에서는 충전 횟수가 29회로 유지된다.

기획 값의 오류 경계는 유효한 나머지 필드 값을 유지한 채 검사 대상 필드 하나씩 바꿔 확인한다. 유한하지 않은 값은 테스트에서 각각 별도 입력으로 넣는다. 유휴 상태는 시간 조작 없이 추가 타격이 없는 상태에서 읽은 값으로 확인한다. 30번째 타격에 대한 이슈 1의 두 상한 시나리오는 이슈 2의 발동 테스트로 교체하는 중간 동작이다.

### EditMode 완료 조건 대조

| 완료 조건 (EditMode) | 맡는 시나리오 |
| --- | --- |
| 첫 직접 타격은 1회이며 비율 1/30 | 정상의 `FeverState.TryCharge`, `FeverState.ChargedHits`, `FeverState.ChargeRatio` |
| 28회에서 직접 타격하면 29회이며 비율 29/30 | 경계의 28회 충전 후 직접 타격에 대한 반환값, 충전량, 비율 |
| 1회 충전 후 자동 타격 또는 클릭을 쉬어도 유지 | 예외의 자동 타격 반환값·충전량 및 정상의 추가 타격 호출 없이 충전량 읽기 |
| 발동 횟수·지속 시간·배율의 잘못된 값 거부 | 예외의 `FeverConfig.IsValid` 8개 항목 |
