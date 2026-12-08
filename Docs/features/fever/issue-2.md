# 이슈 2. 피버 발동부터 종료까지 2배 대미지 받기

> 기준 문서: [issues.md](issues.md), [prd.md](prd.md), [issue-1.md](issue-1.md)

## 시그니처

### 파일 자리

| 타입 | 구성 요소 | 파일 |
| --- | --- | --- |
| `IReadOnlyFeverState` | 읽기 전용 상태 | `Assets/01_Scripts/Ingame/Fever/IReadOnlyFeverState.cs` |
| `FeverState` | 발동·만료·배율 판정 | `Assets/01_Scripts/Ingame/Fever/FeverState.cs` |
| `FeverController` | 단조 증가 시계와 변경 이벤트 | `Assets/01_Scripts/Ingame/Fever/FeverController.cs` |
| `Capybara` | 최종 타격 대미지 전달 | `Assets/01_Scripts/Ingame/Capybara/Capybara.cs` |
| `UI_FeverGauge` | 배너와 잔여 게이지 표시 | `Assets/01_Scripts/UI/Fever/UI_FeverGauge.cs` |

### 선언

아래에는 이번 이슈에서 추가하거나 바꾸는 멤버를 적는다. `ChargedHits`, `ChargeRatio`와 `FeverState.TryCharge`는 이슈 1의 충전 규칙을 유지한다. 타격 진입점은 `TryApplyHit`으로 바꿔 만료 확인과 발동, 배율 계산을 같은 시각에 처리한다. 상태 생성자는 검증된 에셋의 세 값을 받으며, 이슈 1의 테스트도 같은 세 값으로 상태를 만든다. 30번째 타격에 대한 이슈 1의 임시 확인 조건 두 개는 실제 발동 테스트로 교체한다.

```csharp
// HUD가 피버의 활성 상태와 현재 표시 비율을 읽는다.
public interface IReadOnlyFeverState
{
    bool IsActive { get; }
    double RemainingSeconds { get; }
    double GaugeRatio { get; }
}
```

```csharp
// 같은 플레이 시각으로 만료와 타격 배율을 함께 판정한다.
public sealed class FeverState : IReadOnlyFeverState
{
    private readonly double _durationSeconds;
    private readonly double _damageMultiplier;
    private double? _endsAtSeconds;

    public FeverState(int requiredHits, double durationSeconds, double damageMultiplier);
    public bool IsActive { get; }
    public double RemainingSeconds { get; private set; }
    public double GaugeRatio { get; }

    public bool TryAdvance(double playTimeSeconds);
    public bool TryApplyHit(ClickType clickType, double playTimeSeconds, out double damageMultiplier);
}
```

```csharp
// 타격과 화면 갱신을 같은 단조 증가 시계로 처리한다.
public sealed class FeverController : MonoBehaviour
{
    private void Awake();
    private void Update();
    private double GetPlayTimeSeconds();
    public double GetHitMultiplier(ClickType clickType);
}
```

```csharp
// 배율이 적용된 타격 정보를 골드 지급과 피격 연출에 넘긴다.
public class Capybara : MonoBehaviour
{
    public void Hit(ClickInfo info);
}
```

```csharp
// 충전과 피버 활성을 구분해 백분율과 배너를 갱신한다.
public sealed class UI_FeverGauge : MonoBehaviour
{
    public static int GetDisplayPercent(IReadOnlyFeverState state);
    private void Refresh();
}
```

`TryAdvance`는 경과 시간으로 변경된 상태를 알린다. `TryApplyHit`은 먼저 만료를 확인하고 타격을 처리한 뒤, 표시 상태 변경 여부를 반환값으로, 타격에 적용할 배율을 `out`으로 돌려준다. 피버 중 타격도 타이머를 갱신할 수 있으며, 피버 시간을 연장하거나 다음 게이지를 쌓는 동작은 없다. `GaugeRatio`는 평소 `ChargeRatio`, 피버 중에는 남은 시간 ÷ 지속 시간이다. HUD는 비율에 100을 곱하고 충전 중에는 내림, 피버 중에는 올림한다.

### 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `FeverState` 생성자 | 발동 횟수 0 이하, 지속 시간 0 이하 또는 비유한 값, 배율 1 이하 또는 비유한 값 | 잘못된 매개변수에 `ArgumentOutOfRangeException` |
| `TryAdvance`, `TryApplyHit` | 시각이 음수 또는 비유한 값 | `ArgumentOutOfRangeException` |
| `TryApplyHit` | 정의되지 않은 타격 종류 | 타격 배율 1. 타격을 기록하지 않고 호출 시각의 경과만 반영한다. |
| `FeverController.GetHitMultiplier` | 피버 에셋 누락 또는 검증 실패로 상태 초기화에 실패 | 1배를 반환한다. |
| `Capybara.Hit` | 컨트롤러 참조 누락 | 기본 대미지를 골드와 연출에 전달한다. |
| `UI_FeverGauge.GetDisplayPercent` | 읽을 상태가 없음 | 0을 반환한다. |

## Play로 확인

- Given 직접 타격을 29회 한 상태, When 30번째로 직접 타격한다, Then `Banner`가 켜지고 `Banner/Label`에 `FEVER MODE`가 보이며 발동 타격의 골드 획득량과 대미지 숫자가 기본값의 2배다.
- Given 피버가 발동한 상태, When 피버 중 카피바라를 직접 타격하고 오리의 자동 타격을 기다린다, Then 두 타격 모두 골드 획득량과 대미지 숫자가 각각 기본값의 2배다.
- Given 피버가 시작된 상태, When 타격을 쉬며 시간이 흐르는 모습을 본다, Then `Banner`가 보이는 동안 `Gauge/Fill`이 줄어들고 `Gauge/Percent`는 `100%`에서 `0%`를 향해 내려간다.
- Given 피버 진행 중 출석 팝업을 연 상태, When 앱을 화면에 띄운 채 10초가 지난 뒤 팝업을 닫는다, Then `Banner`는 숨겨지고 `Gauge/Fill`은 비어 있으며 `Gauge/Percent`는 `0%`다.
- Given 피버가 끝난 직후 `Gauge/Percent`가 `0%`인 상태, When 카피바라를 직접 타격한다, Then 기본 대미지가 적용되고 `Gauge/Percent`는 `3%`가 된다.

## 테스트 시나리오

### 정상

- [ ] [정상] `FeverState` 생성자 — 30회·10초·2배 값으로 시작하면 피버가 비활성 상태다.
- [ ] [정상] `FeverState.TryApplyHit` — 29회 충전 후 100초에 직접 타격하면 표시 상태가 바뀌어 `true`를 반환한다.
- [ ] [정상] `FeverState.IsActive` — 29회 충전 후 100초에 직접 타격하면 활성 상태가 된다.
- [ ] [정상] `FeverState.RemainingSeconds` — 30번째 직접 타격을 100초에 처리한 직후 남은 시간은 10초다.
- [ ] [정상] `FeverState.TryApplyHit` — 30번째 직접 타격의 `damageMultiplier`는 2다.
- [ ] [정상] `FeverState.TryApplyHit` — 100초에 발동한 후 103초에 직접 타격하면 해당 타격의 배율은 2다.
- [ ] [정상] `FeverState.TryApplyHit` — 100초에 발동한 후 103초에 자동 타격하면 해당 타격의 배율은 2다.
- [ ] [정상] `FeverState.ChargedHits` — 100초에 발동한 후 103초에 직접 또는 자동 타격해도 타격 직전의 충전 횟수를 유지한다.
- [ ] [정상] `FeverState.RemainingSeconds` — 100초에 발동하고 103초에 직접 또는 자동 타격한 뒤 105초까지 진행하면 남은 시간이 5초다.
- [ ] [정상] `FeverState.TryAdvance` — 100초에 발동한 후 105초로 갱신하면 `true`를 반환한다.
- [ ] [정상] `FeverState.GaugeRatio` — 100초에 발동한 후 105초로 갱신하면 비율은 1/2이다.
- [ ] [정상] `UI_FeverGauge.GetDisplayPercent` — 충전 중인 29/30의 비율을 읽으면 96을 반환한다.
- [ ] [정상] `UI_FeverGauge.GetDisplayPercent` — 피버 중인 1/2의 비율을 읽으면 50을 반환한다.

### 경계

- [ ] [경계] `FeverState.GaugeRatio` — 발동 직후 게이지 비율은 1이다.
- [ ] [경계] `UI_FeverGauge.GetDisplayPercent` — 발동 직후 전체 비율을 읽으면 100을 반환한다.
- [ ] [경계] `UI_FeverGauge.GetDisplayPercent` — 지속 시간이 10초인 피버에 0.05초 남았으면 1을 반환한다.
- [ ] [경계] `FeverState.TryAdvance` — 100초에 발동한 즉시 같은 시각 100초로 다시 갱신하면 `false`를 반환한다.
- [ ] [경계] `FeverState.TryAdvance` — 100초에 발동하고 타격 없이 110초로 갱신하면 게이지가 0이 된다.
- [ ] [경계] `FeverState.IsActive` — 100초에 발동하고 110초에 자동 타격하면 비활성 상태가 된다.
- [ ] [경계] `FeverState.ChargedHits` — 100초에 발동하고 110초에 자동 타격하면 충전량은 0회다.
- [ ] [경계] `FeverState.TryApplyHit` — 100초에 발동하고 110초에 자동 또는 직접 타격하면 해당 타격의 배율은 1이다.
- [ ] [경계] `FeverState.ChargedHits` — 100초에 발동하고 110초에 직접 타격하면 다음 충전은 1회다.

### 예외

- [ ] [예외] `FeverState` 생성자 — 나머지 입력이 정상일 때 필요한 횟수가 0이면 `ArgumentOutOfRangeException`을 던진다.
- [ ] [예외] `FeverState` 생성자 — 나머지 입력이 정상일 때 지속 시간이 0 또는 `double.NaN`이면 각 입력에 `ArgumentOutOfRangeException`을 던진다.
- [ ] [예외] `FeverState` 생성자 — 나머지 입력이 정상일 때 배율이 1 또는 `double.PositiveInfinity`이면 각 입력에 `ArgumentOutOfRangeException`을 던진다.
- [ ] [예외] `FeverState.TryAdvance` — 시각으로 −1 또는 `double.NaN`을 넘기면 각 입력에 `ArgumentOutOfRangeException`을 던진다.
- [ ] [예외] `FeverState.TryApplyHit` — 직접 타격과 함께 시각으로 −1 또는 `double.PositiveInfinity`를 넘기면 각 입력에 `ArgumentOutOfRangeException`을 던진다.
- [ ] [예외] `FeverState.TryApplyHit` — 발동 후 1초에 `(ClickType)99`를 넘기면 배율은 1이다.
- [ ] [예외] `FeverState.ChargedHits` — 충전량 1회일 때 `(ClickType)99`를 넘기면 충전량이 1회로 유지된다.
- [ ] [예외] `UI_FeverGauge.GetDisplayPercent` — 상태가 `null`이면 0을 반환한다.

### EditMode 완료 조건 대조

| 완료 조건 (EditMode) | 맡는 시나리오 |
| --- | --- |
| 29회 이후 발동, 10초 지속, 발동 타격 2배 | 정상의 100초 발동 시 변경 반환값·활성 여부·남은 시간·배율 |
| 피버 중 직접·자동 모두 2배, 충전량과 종료 시점 유지 | 정상의 103초 직접·자동 타격 및 105초 남은 시간 |
| 5초 후 비율 1/2 | 정상의 105초 갱신 및 비율 |
| 0.05초 남았을 때 1% | 경계의 `GetDisplayPercent` |
| 정확히 10초에 자동 타격하면 종료·0회·1배 | 경계의 110초 자동 타격 |
| 정확히 10초에 직접 타격하면 1배로 다음 충전 1회 | 경계의 110초 직접 타격 |
