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

- [x] [정상] `FeverConfig.RequiredHits` — 발동 횟수 필드에 30을 넣으면 30을 읽는다.
- [x] [정상] `FeverConfig.DurationSeconds` — 지속 시간 필드에 10초를 넣으면 10초를 읽는다.
- [x] [정상] `FeverConfig.DamageMultiplier` — 대미지 배율 필드에 2를 넣으면 2를 읽는다.
- [x] [정상] `FeverConfig.IsValid` — 발동 30회·지속 10초·배율 2를 설정하면 `true`다.
- [x] [정상] `FeverState` 생성자 — 발동 횟수 30으로 생성하면 충전량 0회에서 시작한다.
- [x] [정상] `FeverState.TryCharge` — 충전량 0회에서 `ClickType.Manual`을 처리하면 `true`를 반환한다.
- [x] [정상] `FeverState.ChargedHits` — 충전량 0회에서 직접 타격 1회를 처리한 뒤 `IReadOnlyFeverState`로 읽으면 1회다.
- [x] [정상] `FeverState.ChargeRatio` — 발동 횟수 30회에서 첫 직접 타격을 처리한 뒤 `IReadOnlyFeverState`로 읽으면 1/30이다.
- [x] [정상] `FeverState.ChargedHits` — 직접 타격 1회 뒤 추가 타격 호출 없이 값을 다시 읽으면 1회가 유지된다.

### 경계

- [x] [경계] `FeverState.ChargeRatio` — 발동 횟수 30회이고 타격 전이면 비율은 0이다.
- [x] [경계] `FeverState.TryCharge` — 발동 횟수 30회이고 28회 충전된 상태에서 직접 타격하면 `true`를 반환한다.
- [x] [경계] `FeverState.ChargedHits` — 발동 횟수 30회이고 28회 충전된 상태에서 직접 타격하면 29회가 된다.
- [x] [경계] `FeverState.ChargeRatio` — 발동 횟수 30회이고 28회 충전된 상태에서 직접 타격하면 29/30이 된다.
- [x] [경계] `FeverConfig.IsValid` — 발동 1회·지속 0.5초·배율 1.5는 설정 범위에 포함된다.
- [x] [경계] `FeverState` 생성자 — 발동 횟수 1로 생성하면 충전량 0회에서 시작한다.

### 예외

- [x] [예외] `FeverConfig.IsValid` — 발동 0회·지속 10초·배율 2이면 `false`다.
- [x] [예외] `FeverConfig.IsValid` — 발동 −1회·지속 10초·배율 2이면 `false`다.
- [x] [예외] `FeverConfig.IsValid` — 발동 30회·지속 0초·배율 2이면 `false`다.
- [x] [예외] `FeverConfig.IsValid` — 발동 30회·지속 −1초·배율 2이면 `false`다.
- [x] [예외] `FeverConfig.IsValid` — 다른 값이 정상일 때 지속 시간이 `double.NaN`, `double.PositiveInfinity`, `double.NegativeInfinity`인 각 경우에 `false`다.
- [x] [예외] `FeverConfig.IsValid` — 발동 30회·지속 10초·배율 1이면 `false`다.
- [x] [예외] `FeverConfig.IsValid` — 발동 30회·지속 10초·배율 0.5이면 `false`다.
- [x] [예외] `FeverConfig.IsValid` — 다른 값이 정상일 때 배율이 `double.NaN`, `double.PositiveInfinity`, `double.NegativeInfinity`인 각 경우에 `false`다.
- [x] [예외] `FeverState` 생성자 — 발동 횟수 0 또는 −1로 생성하면 각 경우에 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `FeverState.TryCharge` — 직접 타격 1회로 충전한 뒤 `ClickType.Auto`를 넘기면 `false`를 반환한다.
- [x] [예외] `FeverState.ChargedHits` — 직접 타격 1회로 충전한 뒤 `ClickType.Auto`를 넘기면 충전 횟수는 1회다.
- [x] [예외] `FeverState.TryCharge` — 직접 타격 1회로 충전한 뒤 `(ClickType)99`를 넘기면 `false`를 반환한다.
- [x] [예외] `FeverState.ChargedHits` — 직접 타격 1회로 충전한 뒤 `(ClickType)99`를 넘기면 충전 횟수는 1회다.
- [x] [예외] `FeverState.TryCharge` — 발동 횟수 30회이고 29회 충전된 상태에서 직접 타격하면 이슈 1에서는 `false`를 반환한다.
- [x] [예외] `FeverState.ChargedHits` — 발동 횟수 30회이고 29회 충전된 상태에서 직접 타격하면 이슈 1에서는 충전 횟수가 29회로 유지된다.

기획 값의 오류 경계는 유효한 나머지 필드 값을 유지한 채 검사 대상 필드 하나씩 바꿔 확인한다. 유한하지 않은 값은 테스트에서 각각 별도 입력으로 넣는다. 유휴 상태는 시간 조작 없이 추가 타격이 없는 상태에서 읽은 값으로 확인한다. 30번째 타격에 대한 이슈 1의 두 상한 시나리오는 이슈 2의 발동 테스트로 교체하는 중간 동작이다.

### EditMode 완료 조건 대조

| 완료 조건 (EditMode) | 맡는 시나리오 |
| --- | --- |
| 첫 직접 타격은 1회이며 비율 1/30 | 정상의 `FeverState.TryCharge`, `FeverState.ChargedHits`, `FeverState.ChargeRatio` |
| 28회에서 직접 타격하면 29회이며 비율 29/30 | 경계의 28회 충전 후 직접 타격에 대한 반환값, 충전량, 비율 |
| 1회 충전 후 자동 타격 또는 클릭을 쉬어도 유지 | 예외의 자동 타격 반환값·충전량 및 정상의 추가 타격 호출 없이 충전량 읽기 |
| 발동 횟수·지속 시간·배율의 잘못된 값 거부 | 예외의 `FeverConfig.IsValid` 8개 항목 |

## 자율 루프 STOP

- 일시: 2026-12-08
- 단계: 시나리오
- 이유: `Docs/features/fever/issue-1.md`가 이미 있어 기존 문서를 다시 쓰거나 이어 쓸 수 없다.
- 지난 단계: 사전 점검 OK
- 작업 트리: 중단 기록을 추가하기 전 변경 없음.

## 자율 루프 STOP

- 일시: 2026-12-08
- 단계: Green
- 이유: `FeverStateTests.cs`의 공백 서식 오류로 lint 실패. Green 단계에서는 테스트 파일 수정이 금지되어 있다.
- 지난 단계: 사전 점검 OK, 시나리오 OK, Red OK (신규 30개 구현 없음, 기존 158개 통과). Green 테스트 188개 통과, 컴파일 오류 0개.
- 작업 트리: 커밋하지 않은 변경이 남아 있다.
  - `M Assets/01_Scripts/Ingame/Capybara/Capybara.cs`
  - `M Docs/features/fever/issue-1.md`
  - `?? Assets/01_Scripts/Ingame/Fever.meta`
  - `?? Assets/01_Scripts/Ingame/Fever/`
  - `?? Assets/01_Scripts/Tests/Editor/Fever.meta`
  - `?? Assets/01_Scripts/Tests/Editor/Fever/`
  - `?? Assets/01_Scripts/UI/Fever.meta`
  - `?? Assets/01_Scripts/UI/Fever/`

## 자율 루프 STOP

- 일시: 2026-12-08
- 단계: 화면 연결
- 이유: `Assets/07_Data/FeverConfig.asset`이 없고, 화면 연결 단계의 허용 목록에는 Game 그룹에 빈 FeverController 오브젝트를 생성하는 작업이 없다. 누락된 에셋 생성도 금지되어 있다.
- 지난 단계: 사전 점검 OK, 시나리오 OK, Red OK, Green OK (컴파일 오류 0, 테스트 188/188, lint 통과).
- Editor 상태: Play 중지 확인, 씬 수정 없음.
- 작업 트리: 커밋하지 않은 코드, 테스트 및 이 문서 변경이 남아 있다.

## 자율 루프 STOP

- 일시: 2026-12-09
- 단계: 완료 조건 검증
- 이유: 직접 타격 1회 후 타격 없이 시간이 지나도 충전량이 유지되는 EditMode 완료 조건이 부분 충족이다. 기존 테스트는 충전량을 주입한 직후 읽을 뿐 경과 전후를 비교하지 않는다.
- 지난 단계: 사전 점검 OK, 시나리오 OK, Red OK, Green OK (테스트 188/188, lint 통과), 화면 연결 OK.
- Editor 상태: Play 중지 확인. 사용자 설정 FeverConfig 30회·10초·2배 확인.
- 작업 트리: 커밋하지 않은 씬·프리팹·코드·테스트·문서 및 FeverConfig 에셋 변경이 남아 있다. `Assets/06_Font/LilitaOne SDF.asset`에도 별도 변경이 있다.

## 자율 루프 STOP

- 일시: 2026-12-09
- 단계: Play 확인
- 이유: `simulate_pointer` 입력이 로그인 버튼과 카피바라에 전달되지 않아 실제 직접 타격 조건을 확인하지 못했다. 초기 Fill 0, Percent 0%, Banner 숨김은 통과했다 (`Logs/tdd-auto-loop/fever-issue-1/play-1.png`).
- 지난 단계: 사전 점검 OK, 시나리오 OK, Red OK, Green OK, 화면 연결 OK, 완료 조건 검증 OK (EditMode 4/4). 테스트 188/188 및 lint 통과.
- Editor 상태: Play 중지 확인, 테스트 계정과 골드 PlayerPrefs 복원 확인.
- 작업 트리: 피버 코드·테스트·씬·프리팹·에셋·문서의 커밋되지 않은 변경이 남아 있다. 범위 밖 `Assets/06_Font/LilitaOne SDF.asset`과 `Docs/features/roullet/` 변경도 있다.

## 자율 루프 결과

> 2026-12-09, /tdd-auto-loop로 진행. 기존 문서 사용, 테스트 보완, FeverController 생성 및 기존 FeverConfig 사용은 사용자 지시에 따라 진행했다.

| 단계 | 결과 | 비고 |
| --- | --- | --- |
| 사전 점검 | OK | 최초 실행 기준 |
| 시나리오 | OK | 30개, EditMode 조건 4개 대응 |
| Red | OK | 새 테스트 30개 구현 없음으로 실패, 기존 158개 통과 |
| Green | OK | 테스트 188개 통과, lint 통과 |
| 화면 연결 | OK | 컨트롤러, 설정, 타격 및 HUD 연결 |
| 완료 조건 검증 | OK | EditMode 4/4 |
| Play 확인 | OK | 통과 1, 확인 못 함 4 |
| Refactor | OK | 반영 0개, 테스트 188개 및 lint 통과 |
| Play 재확인 | 건너뜀 | 반영된 리팩터 없음 |

### 화면 연결

- [x] GameScene의 Game 그룹에 FeverController를 배치하고 FeverConfig, Capybara, UI_FeverGauge를 연결했다.
- [x] UI_FeverGauge 프리팹에 Fill, Percent, Banner를 연결했다.
- 건너뜀: 없음

### Play로 확인한 완료 조건

- [x] 초기 Fill은 비고 Percent는 0%, Banner는 숨겨진다.
  - 근거: Fill=0, Percent=0%, Banner 비활성, 1080×2400 / 스크린샷 `Logs/tdd-auto-loop/fever-issue-1/play-1.png`

### 사람이 확인할 것

- [ ] 처음 직접 타격하면 Fill이 1/30이고 Percent는 3%, Banner는 숨겨진다.
- [ ] 29번째 직접 타격 후 Percent는 96%, Banner는 숨겨진다.
- [ ] 일부 충전 후 빗맞히기, 자동 타격, 대기 시 게이지가 유지된다.
- [ ] 설정 에셋을 연결하지 않으면 오류와 0% 표시가 나오고 기본 대미지 및 골드 지급이 유지된다.
  - 확인 못 한 이유: Game 뷰 포커스 후에도 포인터 시뮬레이션 입력이 게임에 전달되지 않았다. 마지막 항목은 설정을 비운 테스트 상태에서 확인해야 한다.

### 검증이 남긴 것

- 경계 빈 곳: 설정 누락·오류와 컨트롤러 참조 누락 시 기본 타격의 별도 자동 테스트가 없다.
- 더할 시나리오: 설정 오류 시 컨트롤러 상태와 기본 타격 경로 검증.
