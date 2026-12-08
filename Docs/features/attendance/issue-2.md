# 이슈 2. 오늘 보상 받기

> 기준 문서: [issues.md](issues.md), [prd.md](prd.md)

## 시그니처

### 파일 자리

| 타입 | 계층 | 파일 |
| --- | --- | --- |
| `AttendanceStatus` | 4.Domain | `Assets/01_Scripts/Outgame/Attendance/4.Domain/AttendanceStatus.cs` |
| `IClock` | 4.Domain | `Assets/01_Scripts/Outgame/Attendance/4.Domain/IClock.cs` |
| `IReadOnlyAttendance` | 4.Domain | `Assets/01_Scripts/Outgame/Attendance/4.Domain/IReadOnlyAttendance.cs` |
| `Attendance` | 4.Domain | `Assets/01_Scripts/Outgame/Attendance/4.Domain/Attendance.cs` |
| `SystemClock` | 5.Repository | `Assets/01_Scripts/Outgame/Attendance/5.Repository/SystemClock.cs` |
| `AttendanceManager` (수정) | 3.Manager | `Assets/01_Scripts/Outgame/Attendance/3.Manager/AttendanceManager.cs` |
| `ClaimAttendanceRewardUseCase` | 2.UseCase | `Assets/01_Scripts/Outgame/Attendance/2.UseCase/ClaimAttendanceRewardUseCase.cs` |
| `UI_AttendancePopup` (수정) | 1.Presentation | `Assets/01_Scripts/UI/Attendance/UI_AttendancePopup.cs` |
| `UI_AttendanceSlot` (수정) | 1.Presentation | `Assets/01_Scripts/UI/Attendance/UI_AttendanceSlot.cs` |

이 이슈에는 저장이 없으므로 저장소 인터페이스와 구현체는 만들지 않는다(이슈 3). 로그인 확인도 이슈 3에서 한다.
`UI_AttendanceButton`은 바꾸지 않는다(레드닷과 자동 열기는 이슈 5).

### 선언

```csharp
// 오늘 날짜 기준 출석 판정 결과.
public enum AttendanceStatus
{
    Claimable,          // 오늘 받을 수 있음
    ClaimedToday,       // 오늘 이미 받음
    BlockedFutureDate   // 마지막 수령 날짜가 오늘보다 미래라 막힘 (규칙은 이슈 4)
}
```

```csharp
// 현재 시각을 알려 주는 약속. 테스트용 날짜 주입이나 서버 시각 교체를 위해 둔다.
public interface IClock
{
    DateTime Now { get; }
}
```

```csharp
// 출석을 읽기만 하는 약속. UI와 유스케이스는 이 약속으로만 출석을 받아 직접 바꾸지 못한다. 수령은 AttendanceManager.TryClaim으로만 한다.
public interface IReadOnlyAttendance
{
    // 이번 바퀴에서 받은 칸 수(0~7).
    int ClaimedCount { get; }

    // 마지막으로 받은 날짜(시·분 없음). 한 번도 받지 않았으면 null.
    DateTime? LastClaimDate { get; }

    // 오늘 날짜 기준 판정.
    AttendanceStatus GetStatus(DateTime today);

    // 오늘 받을 칸 번호(1~7). 받을 수 있는 날(Claimable)의 값만 이 이슈에서 정한다.
    int GetNextDay(DateTime today);

    // 오늘 체크해 보일 칸 수.
    int GetCheckedCount(DateTime today);
}
```

```csharp
// 출석 엔티티. 이번 바퀴에서 받은 칸 수와 마지막 수령 날짜를 들고 있고, 같은 날 두 번 받는 것을 막는다. 시계는 모르고 오늘 날짜는 매개변수로 받는다.
public class Attendance : IReadOnlyAttendance
{
    private int _claimedCount;
    private DateTime? _lastClaimDate;

    public int ClaimedCount => _claimedCount;
    public DateTime? LastClaimDate => _lastClaimDate;

    // 받은 칸 수는 0~7이고, 0칸일 때만 날짜가 없다. 날짜는 .Date로 시·분을 버려 저장한다.
    public Attendance(int claimedCount, DateTime? lastClaimDate);

    // 오늘 받을 수 있는지(Claimable), 이미 받았는지(ClaimedToday) 판정한다. 날짜는 .Date로 비교한다.
    public AttendanceStatus GetStatus(DateTime today);

    // 오늘 받을 수 있으면 칸을 하나 채우고 마지막 날짜를 today.Date로 바꾼 뒤 true. 받을 수 없으면 아무것도 바꾸지 않고 false.
    public bool TryClaim(DateTime today);

    // 오늘 받을 칸 번호(1~7).
    public int GetNextDay(DateTime today);

    // 오늘 체크해 보일 칸 수.
    public int GetCheckedCount(DateTime today);
}
```

```csharp
// 기기 로컬 시각을 돌려주는 시계.
public class SystemClock : IClock
{
    public DateTime Now { get; }   // DateTime.Now
}
```

```csharp
// 출석 매니저(이슈 1의 멤버는 그대로). Awake에서 엔티티(0칸, 날짜 없음)와 시계를 만들고, 수령에 성공하면 이벤트로 알린다.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    private IClock _clock;
    private Attendance _attendance;

    // 출석이 바뀌면 알린다. UI는 이 이벤트를 구독하고, 매니저는 UI를 모른다.
    public event Action<IReadOnlyAttendance> OnAttendanceChanged;

    // (기존 검사 뒤에) _clock = new SystemClock(), _attendance = new Attendance(0, null).
    protected override void Awake();

    // 읽기 전용 출석.
    public IReadOnlyAttendance Get();

    // 지금 시각(_clock.Now.Date) 기준 판정, 받을 칸, 체크 칸 수.
    public AttendanceStatus GetStatus();
    public int GetNextDay();
    public int GetCheckedCount();

    // 지금 시각으로 수령을 기록한다. 받을 수 없으면 false이고 알리지 않는다. 성공하면 OnAttendanceChanged를 일으킨다.
    public bool TryClaim();
}
```

```csharp
// 오늘 출석 보상을 받는 일(출석 기록 + 재화 지급)을 맡는 유스케이스. 기록을 먼저 하고 지급을 나중에 한다(ADR-5).
public class ClaimAttendanceRewardUseCase
{
    // 상태가 Claimable이고, 받을 칸의 보상을 더해도 해당 재화 잔액이 유한한지 확인한다.
    public bool CanExecute();

    // CanExecute 다시 확인 → 받을 칸 보상 읽기 → TryClaim → TryAddCurrency. 실패하면 false.
    public bool Execute();
}
```

```csharp
// 출석 창(이슈 1의 멤버는 그대로). 수령 버튼과 안내 문구, 칸 상태를 그린다.
public class UI_AttendancePopup : MonoBehaviour
{
    [SerializeField] private Button _claimButton;
    [SerializeField] private TextMeshProUGUI _messageText;

    private ClaimAttendanceRewardUseCase _claimUseCase;

    // (기존 칸 보상 그리기와 닫기 연결 뒤에) OnAttendanceChanged를 구독하고 처음 한 번 Refresh한다.
    private void Start();
    private void OnDestroy();                                   // 구독 해제
    private void OnClaimButtonClicked();                        // _claimUseCase.Execute()
    private void Refresh(IReadOnlyAttendance attendance);       // ClaimButton 활성화, MessageText, 칸 상태
}
```

```csharp
// 출석 창의 한 칸(이슈 1의 멤버는 그대로). 받을 칸과 받은 칸 표시를 켜고 끈다.
public class UI_AttendanceSlot : MonoBehaviour
{
    [SerializeField] private GameObject _highlight;   // Highlight
    [SerializeField] private GameObject _readyBg;     // ReadyBg. 프리팹에서 한 칸이 비어 있어 null을 허용한다.
    [SerializeField] private GameObject _check;       // Check
    [SerializeField] private GameObject _doneCover;   // DoneCover

    // 받을 칸이면 Highlight·ReadyBg를, 받은 칸이면 Check·DoneCover를 켠다. 아니면 끈다.
    public void SetState(bool isClaimable, bool isClaimed);
}
```

- `MessageText`: 받을 수 있으면 "오늘의 보상을 받으세요!", 아니면 "내일 다시 와 주세요".
- 칸 상태: `GetStatus`가 `Claimable`이고 일차가 `GetNextDay`와 같으면 받을 칸, 일차가 `GetCheckedCount` 이하면 받은 칸.
- `ClaimButton.interactable`은 `ClaimAttendanceRewardUseCase.CanExecute()`로 정한다.

### 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `Attendance` 생성자 | 받은 칸 수가 0보다 작음 | `ArgumentOutOfRangeException` |
| `Attendance` 생성자 | 받은 칸 수가 7보다 큼 | `ArgumentOutOfRangeException` |
| `Attendance` 생성자 | 받은 칸 수 0인데 날짜 있음 | `ArgumentException` |
| `Attendance` 생성자 | 받은 칸 수 1 이상인데 날짜 없음 | `ArgumentException` |
| `Attendance.TryClaim` | 같은 날 이미 받음(`ClaimedToday`) | `false`, 칸 수와 날짜는 그대로 |
| `AttendanceManager.TryClaim` | 받을 수 없음 | `false`, 저장 없음, 이벤트 없음 (Play로 확인) |
| `ClaimAttendanceRewardUseCase.CanExecute` | 상태가 `Claimable`이 아님, 또는 보상을 더하면 잔액이 유한하지 않음 | `false` (싱글톤을 쓰므로 Play로 확인) |
| `ClaimAttendanceRewardUseCase.Execute` | `CanExecute`가 `false` | `false`, 아무것도 바꾸지 않음 (Play로 확인) |
| `ClaimAttendanceRewardUseCase.Execute` | 기록한 뒤 재화 지급이 실패 | `false`와 오류 로그 (ADR-5, 정상에서는 생기지 않음) |

이 이슈에서 정하지 않는 것: 마지막 날짜가 지난 날이거나 미래일 때의 판정과 7칸 뒤 바퀴(이슈 4). 이 이슈의 테스트는 0칸이거나 같은 날 받은 상태만 다룬다.

### PRD와 다르게 정한 것

없음. ADR-1, 3, 5, 7을 그대로 따른다. ADR-7이 열어 둔 `ReadyBg` 처리는 코드에서 `null`을 허용하는 쪽으로 정했다(프리팹은 Unity Editor 작업이라 이 단계에서 고치지 않는다).

## Play로 확인

- [ ] Given 오늘 받을 수 있는 상태에서 출석 창을 열었을 때
  When 창을 보면
  Then 1일차 칸에 `Highlight`·`ReadyBg`가 켜져 있다. `ClaimButton`을 누를 수 있고, `MessageText`는 "오늘의 보상을 받으세요!"다.
- [ ] Given 그 상태에서
  When `ClaimButton`을 누르면
  Then HUD의 젬이 10 오른다. 1일차 칸에 `Check`·`DoneCover`가 켜지고, 창은 열려 있다. `ClaimButton`은 누를 수 없게 바뀌고, `MessageText`는 "내일 다시 와 주세요"가 된다.
- [ ] Given 오늘 이미 받은 상태에서
  When 창을 닫았다가 다시 열면
  Then 받은 칸 체크와 비활성 버튼이 그대로 보인다.
- [ ] Given 받을 재화의 잔액을 PlayerPrefs에서 표현 한계 근처로 바꿔 두었을 때
  When 출석 창을 열면
  Then `ClaimButton`을 누를 수 없고, 출석 기록도 재화도 바뀌지 않는다.

## 테스트 시나리오

- 테스트 파일: `Assets/01_Scripts/Tests/Editor/Attendance/` (`AttendanceTests.cs`, `SystemClockTests.cs`)
- 준비 방법
  - `Attendance`는 생성자로 원하는 상태를 직접 만든다. 시계가 없으므로 날짜는 `new DateTime(2026, 12, 8)`처럼 넘긴다.
  - 날짜가 있는 기준 상태: 1칸, 2026-12-08(`new Attendance(1, new DateTime(2026, 12, 8))`)
- 싱글톤 매니저, 유스케이스, UI는 EditMode에서 돌릴 수 없어 시나리오를 만들지 않는다. 위 Play로 확인에서 맡는다.

### 정상

- [x] [정상] `Attendance 생성자` — 3칸, 2026-12-08로 만들면 `ClaimedCount`는 3이다.
- [x] [정상] `Attendance 생성자` — 3칸, 2026-12-08로 만들면 `LastClaimDate`는 2026-12-08이다.
- [x] [정상] `Attendance 생성자` — 0칸, 날짜 없음(`null`)으로 만들면 `LastClaimDate`는 `null`이다.
- [x] [정상] `Attendance.GetStatus` — 0칸, 날짜 없음에서 2026-12-08로 물으면 `Claimable`이다.
- [x] [정상] `Attendance.GetNextDay` — 0칸, 날짜 없음에서 2026-12-08로 물으면 1이다.
- [x] [정상] `Attendance.TryClaim` — 0칸, 날짜 없음에서 2026-12-08로 부르면 `true`를 돌려준다.
- [x] [정상] `Attendance.TryClaim` — 0칸, 날짜 없음에서 2026-12-08로 부르면 `ClaimedCount`는 1이 된다.
- [x] [정상] `Attendance.TryClaim` — 0칸, 날짜 없음에서 2026-12-08로 부르면 `LastClaimDate`는 2026-12-08이 된다.
- [x] [정상] `Attendance.GetStatus` — 0칸, 날짜 없음에서 2026-12-08로 `TryClaim`한 뒤 같은 날로 물으면 `ClaimedToday`다.
- [x] [정상] `Attendance.GetStatus` — 2026-12-08에 1칸을 받은 출석에서 같은 날로 물으면 `ClaimedToday`다.
- [x] [정상] `Attendance.GetCheckedCount` — 2026-12-08에 1칸을 받은 출석에서 같은 날로 물으면 1이다.
- [x] [정상] `SystemClock.Now` — 부른 시각이 호출 직전과 직후의 `DateTime.Now` 사이에 있다.

### 경계

- [x] [경계] `Attendance 생성자` — 0칸, 날짜 없음(받은 칸 수의 아래 끝)으로 만들면 예외 없이 `ClaimedCount`는 0이다.
- [x] [경계] `Attendance 생성자` — 7칸, 2026-12-08(받은 칸 수의 위 끝)로 만들면 예외 없이 `ClaimedCount`는 7이다.
- [x] [경계] `Attendance.GetCheckedCount` — 0칸, 날짜 없음에서 2026-12-08로 물으면 0이다.
- [x] [경계] `Attendance.TryClaim` — 0칸, 날짜 없음에서 2026-12-08 15:30으로 부르면 `LastClaimDate`는 시·분 없는 2026-12-08이다.
- [x] [경계] `Attendance.GetStatus` — 2026-12-08 00:00에 1칸을 받은 출석에서 2026-12-08 23:59로 물으면 `ClaimedToday`다.

### 예외

- [x] [예외] `Attendance 생성자` — 받은 칸 수가 -1이면 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `Attendance 생성자` — 받은 칸 수가 8이면 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `Attendance 생성자` — 0칸인데 날짜가 2026-12-08이면 `ArgumentException`을 던진다.
- [x] [예외] `Attendance 생성자` — 1칸인데 날짜가 `null`이면 `ArgumentException`을 던진다.
- [x] [예외] `Attendance 생성자` — 7칸인데 날짜가 `null`이면 `ArgumentException`을 던진다.
- [x] [예외] `Attendance.TryClaim` — 2026-12-08에 1칸을 받은 출석에 같은 날 다시 부르면 `false`를 돌려준다.
- [x] [예외] `Attendance.TryClaim` — 2026-12-08에 1칸을 받은 출석에 같은 날 다시 부른 뒤 `ClaimedCount`는 1 그대로다.
- [x] [예외] `Attendance.TryClaim` — 2026-12-08에 1칸을 받은 출석에 같은 날 다시 부른 뒤 `LastClaimDate`는 2026-12-08 그대로다.

## 완료 조건 대조

| 완료 조건 (EditMode) | 맡는 시나리오 |
| --- | --- |
| 0칸, 날짜 없음 + 2026-12-08 상태 → `Claimable`, 받을 칸 1 | `GetStatus` 0칸 `Claimable`, `GetNextDay` 0칸 1 |
| 0칸, 날짜 없음 + `TryClaim` → `true`, 1칸, 날짜 2026-12-08, `ClaimedToday` | `TryClaim` `true`, `ClaimedCount` 1, `LastClaimDate` 2026-12-08, `TryClaim` 뒤 `ClaimedToday` |
| 2026-12-08에 1칸 + 같은 날 `TryClaim` → `false`, 그대로 | `TryClaim` 같은 날 `false`, `ClaimedCount` 그대로, `LastClaimDate` 그대로 |
| 2026-12-08에 1칸 + 같은 날 체크 칸 수 → 1 | `GetCheckedCount` 1 |
| 칸 수 -1·8, 0칸+날짜, 1칸 이상+날짜 없음 → 생성 예외 | 생성자 예외 5개(-1, 8, 0칸+날짜, 1칸+`null`, 7칸+`null`) |

## 자율 루프 결과

> 2026-12-08, /tdd-auto-loop로 진행. 화면 연결과 Play 확인은 하지 않았다.

| 단계 | 결과 | 비고 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 25개 (정상 12, 경계 5, 예외 8), 이미 동작 0개 |
| Red | OK | 구현 없음 25, 아직 안 함 0, 그 밖 0 |
| Green | OK | 1번째 시도, 테스트 96개 통과 |
| 완료 조건 검증 | OK | EditMode 5개 모두 충족 |
| Refactor | OK | 5건 중 5건 반영 |

### Editor에서 할 일

- [ ] `UI_AttendancePopup` 프리팹(`Assets/02_Prefab/UI/UI_AttendancePopup`) 루트의 `UI_AttendancePopup` 컴포넌트에서 `_claimButton`에 `ClaimButton`, `_messageText`에 `MessageText`를 연결한다.
- [ ] 같은 프리팹 `Slot1`~`Slot7`의 `UI_AttendanceSlot` 컴포넌트에서 `_highlight`에 `Highlight`, `_readyBg`에 `ReadyBg`, `_check`에 `Check`, `_doneCover`에 `DoneCover`를 연결한다. `ReadyBg`가 없는 한 칸은 비워 둔다(코드가 `null`을 허용한다). 연결 전에는 `Start`에서 `NullReferenceException`이 난다.
- [ ] GameScene의 Manager 묶음 아래 `AttendanceManager`의 `_rewardTable`에 `Assets/07_Data/AttendanceRewardTable.asset`이 연결돼 있는지 확인한다(이슈 1 작업).

### Play로 확인할 완료 조건

- [ ] Given 오늘 받을 수 있는 상태에서 출석 창을 열었을 때 / When 창을 보면 / Then 1일차 칸에 `Highlight`·`ReadyBg`가 켜져 있다. `ClaimButton`을 누를 수 있고, `MessageText`는 "오늘의 보상을 받으세요!"다.
  - 볼 것: 로그인 후 `AttendanceButton`을 눌러 창을 열고 `Slot1`의 `Highlight`·`ReadyBg`, `ClaimButton`, `MessageText`를 본다. 씬·프리팹 연결: 없음.
- [ ] Given 그 상태에서 / When `ClaimButton`을 누르면 / Then HUD의 젬이 10 오른다. 1일차 칸에 `Check`·`DoneCover`가 켜지고, 창은 열려 있다. `ClaimButton`은 누를 수 없게 바뀌고, `MessageText`는 "내일 다시 와 주세요"가 된다.
  - 볼 것: HUD 젬이 10 오르는지, `Slot1`에 `Check`·`DoneCover`가 켜지는지, 버튼이 회색인지, `MessageText`를 본다. 씬·프리팹 연결: 없음.
- [ ] Given 오늘 이미 받은 상태에서 / When 창을 닫았다가 다시 열면 / Then 받은 칸 체크와 비활성 버튼이 그대로 보인다.
  - 볼 것: `CloseButton`으로 닫고 `AttendanceButton`으로 다시 열어 `Slot1` 체크와 비활성 `ClaimButton`을 본다. 씬·프리팹 연결: 없음.
- [ ] Given 받을 재화의 잔액을 PlayerPrefs에서 표현 한계 근처로 바꿔 두었을 때 / When 출석 창을 열면 / Then `ClaimButton`을 누를 수 없고, 출석 기록도 재화도 바뀌지 않는다.
  - 볼 것: 1일차 보상 종류(젬)의 잔액을 한계 근처로 바꾸고 Play해 `ClaimButton`이 회색인지, 젬과 `Slot1` 체크가 그대로인지 본다. 잔액을 불러오는 `CurrencyManager` 경로는 검증 범위 밖이다.
- [ ] (Refactor 뒤 재확인) `ClaimAttendanceRewardUseCase.cs:16,31` — 수령 버튼을 누르면 HUD 젬이 10 오르고, 받은 뒤 버튼이 비활성으로 바뀌는지 본다.
- [ ] (Refactor 뒤 재확인) `AttendanceManager.cs:13` — 수령 전후로 창을 닫았다가 다시 열어도 받은 칸 체크와 `MessageText`가 올바른지 본다.

### 검증이 남긴 것

- 경계 빈 곳(테스트 없음)
  - 생성자에 시·분이 있는 날짜를 주면 `.Date`로 저장(`Attendance.cs:37`)
  - 1칸 이상의 정상 생성 중 중간 값(예: 6칸)
  - `TryClaim` 성공 뒤 같은 날 다시 `TryClaim`하면 `false`(0칸에서 이어지는 두 번 누르기)
  - `AttendanceManager.TryClaim`, `ClaimAttendanceRewardUseCase.CanExecute`·`Execute` 실패 경로(싱글톤이라 Play로 확인)
- 더할 시나리오
  - [ ] [경계] `Attendance` 생성자 — 1칸, 2026-12-08 15:30으로 만들면 `LastClaimDate`는 시·분 없는 2026-12-08이다
  - [ ] [경계] `Attendance.TryClaim` — 0칸, 날짜 없음에서 2026-12-08로 `TryClaim`한 뒤 같은 날 다시 부르면 `false`를 돌려주고 `ClaimedCount`는 1, `LastClaimDate`는 2026-12-08 그대로다
  - [ ] [경계] `Attendance.GetStatus` — 2026-12-08 00:00에 1칸을 받은 출석에서 같은 날 00:00으로 물으면 `ClaimedToday`다
  - [ ] [정상] `Attendance` 생성자 — 6칸, 2026-12-08로 만들면 `ClaimedCount`는 6이고 `LastClaimDate`는 2026-12-08이다
- 이슈 4로 미룬 것(Green 보고): `GetStatus`는 지난 날·미래 날짜·7칸 뒤 바퀴를 아직 다루지 않는다. `GetNextDay`·`GetCheckedCount`는 `today`를 쓰지 않는다(`IReadOnlyAttendance` 시그니처라 Refactor에서 바꾸지 않았다).
