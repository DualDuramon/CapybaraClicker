# 이슈 5. 레드닷, 자동 열기, 자정 갱신

> 기준 문서: [issues.md](issues.md), [prd.md](prd.md)

## 시그니처

### 파일 자리

| 타입 | 계층 | 파일 |
| --- | --- | --- |
| `UI_AttendanceButton` (수정) | 1.Presentation | `Assets/01_Scripts/UI/Attendance/UI_AttendanceButton.cs` |
| `AttendanceManager` (수정) | 3.Manager | `Assets/01_Scripts/Outgame/Attendance/3.Manager/AttendanceManager.cs` |

새 타입은 없다. 도메인 규칙(`Attendance`, `AttendanceStatus`)과 `IClock`, 저장소, 유스케이스, `UI_AttendancePopup`, `UI_AttendanceSlot`은 코드를 바꾸지 않는다.

- `UI_AttendancePopup`은 이미 `OnAttendanceChanged`를 구독하고 `Refresh`에서 `GetStatus()`·`GetNextDay()`·`GetCheckedCount()`를 매니저에 새로 물어 그린다. 그래서 자정에 이벤트만 오면 열린 창은 다음 칸을 받을 수 있는 상태로 바뀐다.
- `ClaimButton`을 누를 때의 날짜 판단은 `AttendanceManager.TryClaim()`이 누른 시점의 `_clock.Now.Date`로 하므로 바꾸지 않는다.
- HUD 프리팹(`Assets/02_Prefab/UI/HUD.prefab`)에 `RedDot` 오브젝트가 이미 있다. `_redDot` 연결은 Unity Editor에서 한다.

### 선언

```csharp
// (수정) 출석 보상 테이블과 출석 상태를 들고, 수령에 성공하거나 날짜가 바뀌면 이벤트로 알리는 매니저.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    // (추가) 마지막으로 본 오늘 날짜. Awake에서 시계로 채우고 Update에서 비교한다.
    private DateTime _lastSeenDate;

    // (수정) 기존 Awake의 마지막 단계(저장소 만들기, Load) 뒤에 _lastSeenDate = Today를 더한다. 로그인하지 않아 일찍 끝나는 경우는 그대로다.
    protected override void Awake();

    // (추가) 매 프레임 시계의 오늘 날짜를 마지막으로 본 날짜와 비교한다. 바뀌었으면 마지막으로 본 날짜를 고치고 OnAttendanceChanged를 일으킨다. 수령은 기록하지 않으므로 저장하지 않는다.
    private void Update();
}

// (수정) HUD의 출석 버튼. 누르면 출석 창을 열고, 출석이 바뀔 때마다 레드닷을 켜고 끄며, 들어올 때 받을 보상이 있으면 창을 한 번 자동으로 연다.
public class UI_AttendanceButton : MonoBehaviour
{
    [SerializeField] private Button _attendanceButton;
    [SerializeField] private UI_AttendancePopup _popup;
    // (추가) HUD의 RedDot 오브젝트. 받을 보상이 있을 때만 켠다.
    [SerializeField] private GameObject _redDot;

    // (수정) 버튼과 OnAttendanceChanged를 구독하고, 레드닷을 한 번 그린 뒤, 받을 수 있으면 창을 한 번 연다.
    private void Start();

    // (추가) 구독을 해제한다. 매니저가 먼저 파괴된 경우는 건너뛴다.
    private void OnDestroy();

    // (추가) GetStatus()가 Claimable이면 RedDot을 켜고, 아니면(ClaimedToday, BlockedFutureDate) 끈다.
    private void RefreshRedDot(IReadOnlyAttendance attendance);

    // (기존) 출석 창을 연다.
    private void OnAttendanceButtonClicked();
}
```

### 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `AttendanceManager.Update` | 날짜가 그대로 | 아무것도 하지 않는다. 이벤트를 일으키지 않는다 |
| `AttendanceManager.Update` | 로그인하지 않아 `_attendance`나 `_clock`이 없음(`Awake`가 LoginScene을 열고 일찍 끝난 경우) | 아무것도 하지 않고 끝낸다. `NullReferenceException`을 내지 않는다 |
| `UI_AttendanceButton.Start` | 상태가 `ClaimedToday` | `RedDot`을 끄고 창을 열지 않는다 |
| `UI_AttendanceButton.Start` | 상태가 `BlockedFutureDate` | `RedDot`을 끄고 창을 열지 않는다 |
| `UI_AttendanceButton.RefreshRedDot` | 자정 갱신으로 `Claimable`이 됨 | `RedDot`만 켠다. 창을 새로 열지 않는다(자동 열기는 `Start` 한 번뿐) |

### PRD와 다르게 정한 것

없음. ADR-7의 자정 감지(`Update`에서 날짜 비교 후 `OnAttendanceChanged`)와 자동 열기(`UI_AttendanceButton.Start` 한 번)를 그대로 따른다. ADR이 정하지 않은 것 둘만 보충한다: 마지막으로 본 날짜는 `Awake`에서 시계로 채운다(첫 프레임에 거짓 갱신이 일어나지 않게). 로그인 전 `Update`는 아무것도 하지 않는다.

## Play로 확인

- [ ] Given 오늘 받을 보상이 있을 때
  When GameScene에 들어오면
  Then 출석 창이 한 번 자동으로 열리고, HUD의 `RedDot`이 켜져 있다.
- [ ] Given 오늘 이미 받았을 때
  When GameScene에 들어오면
  Then 출석 창이 열리지 않고 `RedDot`은 꺼져 있다.
- [ ] Given `RedDot`이 켜져 있을 때
  When 보상을 받으면
  Then `RedDot`이 꺼진다.
- [ ] Given `LastClaimDate`가 미래라 막혔을 때
  When GameScene에 들어오면
  Then `RedDot`은 꺼져 있고 창은 자동으로 열리지 않는다.
- [ ] Given 오늘 받은 뒤 출석 창을 열어 둔 채 Windows 시각을 자정 직전으로 맞췄을 때
  When 자정이 지나면
  Then `RedDot`이 켜진다. 열린 창은 다음 칸을 받을 수 있는 상태로 바뀌지만, 창이 새로 자동으로 열리지는 않는다.
- [ ] Given 자정 직전에 창을 열어 두었을 때
  When 자정이 지난 뒤 `ClaimButton`을 누르면
  Then 누른 시점의 날짜로 판단해 오늘 칸을 받는다.

## 테스트 시나리오

없음. EditMode 완료 조건이 없다.

## 자율 루프 결과

> 2026-12-08, /tdd-auto-loop로 진행. 이 이슈는 EditMode 완료 조건이 없어 Red·Green·화면 연결·Play 확인을 건너뛰었다. 구현 코드는 만들지 않았다.
>
> 이후 사용자 요청으로 같은 날 이슈 5를 구현했다. 아래 표와 「사람이 확인할 것」은 그 전 상태이고, 현재 결과는 맨 아래 「구현 결과」가 맞다.

| 단계 | 결과 | 비고 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 시그니처와 Play 항목 6개만 적었다. 시나리오 0개 |
| Red | 건너뜀 | EditMode 완료 조건 없음 |
| Green | 건너뜀 | EditMode 완료 조건 없음 |
| 화면 연결 | 건너뜀 | 구현 없음 |
| 완료 조건 검증 | 건너뜀 | EditMode 완료 조건 없음 |
| Play 확인 | 건너뜀 | 구현 없음 |
| Refactor | 건너뜀 | 구현 없음 |
| Play 재확인 | 건너뜀 | 구현 없음 |

### 화면 연결

없음.

### Play로 확인한 완료 조건

없음.

### 사람이 확인할 것

이 이슈의 완료 조건은 모두 Play로 확인하는 것이다. 구현이 아직 없으므로, 구현한 뒤 아래를 확인한다. 위 「Play로 확인」 절과 같은 내용이다.

- [ ] Given 오늘 받을 보상이 있을 때 / When GameScene에 들어오면 / Then 출석 창이 한 번 자동으로 열리고, HUD의 `RedDot`이 켜져 있다.
- [ ] Given 오늘 이미 받았을 때 / When GameScene에 들어오면 / Then 출석 창이 열리지 않고 `RedDot`은 꺼져 있다.
- [ ] Given `RedDot`이 켜져 있을 때 / When 보상을 받으면 / Then `RedDot`이 꺼진다.
- [ ] Given `LastClaimDate`가 미래라 막혔을 때 / When GameScene에 들어오면 / Then `RedDot`은 꺼져 있고 창은 자동으로 열리지 않는다.
- [ ] Given 오늘 받은 뒤 출석 창을 열어 둔 채 Windows 시각을 자정 직전으로 맞췄을 때 / When 자정이 지나면 / Then `RedDot`이 켜진다. 열린 창은 다음 칸을 받을 수 있는 상태로 바뀌지만, 창이 새로 자동으로 열리지는 않는다.
- [ ] Given 자정 직전에 창을 열어 두었을 때 / When 자정이 지난 뒤 `ClaimButton`을 누르면 / Then 누른 시점의 날짜로 판단해 오늘 칸을 받는다.

### 검증이 남긴 것

없음. 검증 단계를 건너뛰었다.

## 구현 결과

> 2026-12-08, 사용자 요청으로 구현했다. EditMode 완료 조건이 없는 이슈라 테스트는 새로 만들지 않았다. 구현·화면 연결·Play 확인은 서브에이전트가 `unity-editor-mcp`로 했다.

| 단계 | 결과 | 비고 |
| --- | --- | --- |
| 구현 | OK | 컴파일 오류 0, 기존 테스트 158개 통과, 스타일 검사 통과 |
| 화면 연결 | OK | 1차는 STOP(아래 참고), 2차 OK. `GameScene` 1건 연결 |
| Play 확인 | OK | 6개 모두 통과(그중 2개는 자정 모사) |
| Refactor | 건너뜀 | 요청 범위가 구현까지였다 |
| Play 재확인 | 건너뜀 | Refactor를 하지 않았다 |

### 구현한 것

- `AttendanceManager.cs`: `_lastSeenDate` 추가, `Awake` 끝에서 오늘 날짜로 채움, `Update`에서 날짜가 바뀌면 `_lastSeenDate`를 고치고 `OnAttendanceChanged`를 일으킴(로그인 전에는 아무것도 하지 않음, 저장하지 않음)
- `UI_AttendanceButton.cs`: `_redDot` 추가, `Start`에서 구독·레드닷 그리기·받을 수 있으면 창 한 번 열기, `OnDestroy`에서 해제, `RefreshRedDot`

### 화면 연결

- [x] `Assets/00.Scenes/GameScene.unity` > HUD 인스턴스 > `TopBar/AttendanceButton` > `UI_AttendanceButton._redDot` ← `TopBar/AttendanceButton/RedDot`
- 1차 연결은 STOP했다. `UI_AttendanceButton`이 `HUD.prefab`에는 없고 `GameScene`의 HUD 인스턴스에만 추가된 컴포넌트로 붙어 있어서 프리팹에 연결할 수 없었다. 기존 연결(`_attendanceButton`, `_popup`)도 씬에서 하고 있어서, `_redDot`도 같은 씬 컴포넌트에 연결했다. 프리팹 override는 만들지 않았고 `HUD.prefab`은 바뀌지 않았다. `UI_AttendanceButton`을 프리팹으로 옮길지는 정하지 않았다.

### Play로 확인한 완료 조건

- [x] 오늘 받을 보상이 있을 때 GameScene에 들어오면 출석 창이 한 번 자동으로 열리고 `RedDot`이 켜져 있다.
  - 근거: 상태 `Claimable`, `popupOpen=true`, `redDot=true`. `CloseButton`으로 닫고 약 30프레임이 지나도 다시 열리지 않았다 / 스크린샷 `Logs/tdd-auto-loop/attendance-issue-5/play-1.png`
- [x] 오늘 이미 받았을 때 GameScene에 들어오면 창이 열리지 않고 `RedDot`은 꺼져 있다.
  - 근거: 상태 `ClaimedToday`, `popupOpen=false`, `redDot=false` / `play-2.png`
- [x] `RedDot`이 켜져 있을 때 보상을 받으면 `RedDot`이 꺼진다.
  - 근거: 누르기 전 `redDot=true`, `ClaimButton`을 눌러 Gem 0 → 10 뒤 `redDot=false` / `play-3.png`
- [x] `LastClaimDate`가 미래라 막혔을 때 GameScene에 들어오면 `RedDot`은 꺼져 있고 창은 자동으로 열리지 않는다.
  - 근거: 상태 `BlockedFutureDate`, `popupOpen=false`, `redDot=false` / `play-4.png`
- [x] 오늘 받은 뒤 창을 열어 둔 채 자정이 지나면 `RedDot`이 켜지고, 열린 창은 다음 칸을 받을 수 있는 상태로 바뀌며, 창이 새로 자동으로 열리지는 않는다.
  - 근거: **시뮬레이션** — 기기 날짜를 바꾸지 않고 `_lastSeenDate`와 수령 날짜(private 필드)를 어제로 되돌렸다. `Update`가 날짜 변화를 감지해 `redDot=true`, `ClaimButton` 활성, `Slot2 Highlight` 켜짐, `MessageText="오늘의 보상을 받으세요!"`가 됐다. 창을 닫고 다시 모사해도 창이 열리지 않았다 / `play-5.png`
- [x] 자정 직전에 창을 열어 두었다가 자정이 지난 뒤 `ClaimButton`을 누르면 누른 시점의 날짜로 판단해 오늘 칸을 받는다.
  - 근거: **시뮬레이션** — 위와 같은 방법. 누른 뒤 `ClaimedCount=2`, `LastClaimDate`=오늘, Gem +10(2일차 보상) / `play-6.png`

### 사람이 확인할 것

- [ ] 실제 시계로 자정을 넘기는 경우. 위 두 항목(자정)은 `_lastSeenDate`를 어제로 되돌려 `Update`의 날짜 비교 경로를 태운 것이고, 기기 시계가 실제로 자정을 넘는 상황은 재현하지 않았다. Windows 시각을 자정 직전으로 맞추고 출석 창을 열어 둔 채 자정이 지나, `RedDot`이 켜지고 창이 다음 칸을 받을 수 있는 상태로 바뀌며 새로 열리지 않는지 본다. 그 뒤 `ClaimButton`을 눌러 오늘 칸을 받는지 본다.

### 남긴 것

- Refactor와 Play 재확인을 하지 않았다. 필요하면 `/tdd-refactor attendance 5`로 하고, 코드를 바꾸면 Play를 다시 확인한다.
- `UI_AttendanceButton`이 `HUD.prefab`이 아닌 씬 인스턴스에만 있다. 프리팹으로 옮길지 정하지 않았다.
