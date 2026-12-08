# 이슈 4. 다음 날 이어 받기와 7칸 바퀴

> 기준 문서: [issues.md](issues.md), [prd.md](prd.md)

## 시그니처

### 파일 자리

| 타입 | 계층 | 파일 |
| --- | --- | --- |
| `Attendance` (수정) | 4.Domain | `Assets/01_Scripts/Outgame/Attendance/4.Domain/Attendance.cs` |

새 타입은 없다. 이 이슈는 이슈 2에서 만든 `Attendance`의 판정 네 개(`GetStatus`, `TryClaim`, `GetNextDay`, `GetCheckedCount`)에 날짜 규칙을 더한다. 메서드 이름, 매개변수, 반환 타입은 그대로다.

`AttendanceStatus`, `IReadOnlyAttendance`, `IClock`, `AttendanceManager`, `ClaimAttendanceRewardUseCase`, 저장소, UI 세 클래스는 코드를 바꾸지 않는다.

- `UI_AttendancePopup.Refresh`는 이미 `GetStatus() != Claimable`이면 "내일 다시 와 주세요"와 받을 칸 없음으로 그린다. 그래서 `BlockedFutureDate`는 `ClaimedToday`와 같은 모습이 된다.
- 같은 `Refresh`가 `GetCheckedCount()`와 `GetNextDay()`를 그대로 쓰므로, 7칸을 받은 다음 날의 체크 지우기와 1일차 받기는 `Attendance`가 값만 맞게 돌려주면 따라온다.

### 선언

```csharp
// 출석 엔티티. 이번 바퀴에서 받은 칸 수와 마지막 수령 날짜를 들고 있고, 날짜 비교로 다음 칸을 받게 하며 같은 날과 미래 날짜는 막는다. 7칸 뒤에는 1칸으로 돌아간다. 시계는 모르고 오늘 날짜는 매개변수로 받는다.
public class Attendance : IReadOnlyAttendance
{
    private int _claimedCount;
    private DateTime? _lastClaimDate;

    public int ClaimedCount => _claimedCount;
    public DateTime? LastClaimDate => _lastClaimDate;

    // (이슈 2와 같다) 받은 칸 수는 0~7이고, 0칸일 때만 날짜가 없다. 날짜는 .Date로 시·분을 버려 저장한다.
    public Attendance(int claimedCount, DateTime? lastClaimDate);

    // today.Date와 마지막 수령 날짜(.Date)를 비교해 판정한다.
    //   마지막 날짜가 없거나 today.Date보다 과거 -> Claimable (빠진 날이 며칠이어도 같다)
    //   마지막 날짜 == today.Date               -> ClaimedToday
    //   마지막 날짜 > today.Date                -> BlockedFutureDate
    public AttendanceStatus GetStatus(DateTime today);

    // Claimable일 때만 칸을 채운다. 7칸이었으면 1칸으로 돌아가고, 아니면 하나 늘린다. 마지막 날짜는 today.Date로 바꾼다.
    // ClaimedToday나 BlockedFutureDate이면 아무것도 바꾸지 않고 false.
    public bool TryClaim(DateTime today);

    // 받을 칸 번호(1~7). 7칸을 받은 상태(당일이든 다음 날이든)면 1, 아니면 받은 칸 수 + 1.
    public int GetNextDay(DateTime today);

    // 체크해 보일 칸 수. 7칸을 받았고 마지막 날짜가 today.Date보다 과거면 0(새 바퀴), 그 밖에는 받은 칸 수.
    // 마지막 날짜가 미래(BlockedFutureDate)면 ClaimedToday와 같은 모습이어야 하므로 받은 칸 수 그대로다.
    public int GetCheckedCount(DateTime today);
}
```

### 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `Attendance.GetStatus` | 마지막 날짜가 today.Date보다 미래 | `BlockedFutureDate` |
| `Attendance.TryClaim` | 마지막 날짜가 today.Date보다 미래(`BlockedFutureDate`) | `false`, 칸 수와 날짜는 그대로. 7칸이어도 1칸으로 돌아가지 않는다 |
| `Attendance.TryClaim` | 같은 날 이미 받음(`ClaimedToday`) | `false`, 칸 수와 날짜는 그대로 (이슈 2와 같다) |
| `Attendance` 생성자 | 받은 칸 수 0 미만 또는 7 초과, 0칸인데 날짜 있음, 1칸 이상인데 날짜 없음 | 이슈 2와 같다. 이 이슈에서 바꾸지 않아 이슈 2 시나리오가 맡는다 |

### PRD와 다르게 정한 것

없음. ADR-1, 2를 그대로 따른다. ADR이 정하지 않은 것 하나만 보충한다: `GetNextDay`는 "받을 칸 번호(1~7)"라는 약속을 지키려고, 7칸을 받은 당일에도 8이 아니라 1을 돌려준다(이슈 2의 `칸 수 + 1`은 7칸에서 8이 된다).

## Play로 확인

- 날짜는 Windows 날짜를 바꾸거나, PlayerPrefs의 `LastClaimDate`를 과거로 고쳐서 바꾼다.

- [ ] Given 어제 1일차를 받은 기록이 있을 때
  When 창을 열면
  Then 1일차에 체크, 2일차에 `Highlight`·`ReadyBg`가 보인다. 받으면 2일차 보상(젬 10)이 들어온다.
- [ ] Given 어제 7일차를 받은 기록이 있을 때
  When 창을 열면
  Then 7칸 체크가 모두 지워지고 1일차를 받을 수 있다.
- [ ] Given 오늘 7일차를 받았을 때
  When 창을 닫았다가 다시 열면
  Then 7칸이 모두 체크된 채로 보인다.
- [ ] Given `LastClaimDate`를 내일 날짜로 고쳐 두었을 때
  When 창을 열면
  Then `ClaimButton`을 누를 수 없고 `MessageText`는 "내일 다시 와 주세요"다.

## 테스트 시나리오

- 테스트 파일: `Assets/01_Scripts/Tests/Editor/Attendance/AttendanceTests.cs` (이미 있는 파일에 더한다)
- 준비 방법
  - 생성자로 원하는 상태를 직접 만든다(예: `new Attendance(7, new DateTime(2026, 12, 8))`). 시계가 없으므로 오늘 날짜는 `new DateTime(2026, 12, 9)`처럼 넘긴다.
  - 시·분이 있는 날짜는 `new DateTime(2026, 12, 8, 23, 59, 0)`처럼 넘긴다.
- 싱글톤 매니저, 유스케이스, UI는 EditMode에서 돌릴 수 없어 시나리오를 만들지 않는다. 위 Play로 확인에서 맡는다.
- 줄 끝의 `(이미 동작)`은 앞 이슈에서 구현한 코드로 이미 통과할 것으로 읽은 시나리오다.

### 정상

- [x] [정상] `Attendance.TryClaim` — 2026-12-08에 1칸을 받은 출석에 2026-12-09로 부르면 `true`를 돌려준다 (이미 동작)
- [x] [정상] `Attendance.TryClaim` — 2026-12-08에 1칸을 받은 출석에 2026-12-09로 부르면 `ClaimedCount`는 2가 된다 (이미 동작)
- [x] [정상] `Attendance.TryClaim` — 2026-12-08에 1칸을 받은 출석에 2026-12-09로 부르면 `LastClaimDate`는 2026-12-09가 된다 (이미 동작)
- [x] [정상] `Attendance.GetNextDay` — 2026-12-08에 1칸을 받은 출석에서 2026-12-09로 물으면 2다 (이미 동작)
- [x] [정상] `Attendance.GetCheckedCount` — 2026-12-08에 1칸을 받은 출석에서 2026-12-09로 물으면 1이다 (이미 동작)
- [x] [정상] `Attendance.TryClaim` — 2026-12-08에 1칸을 받은 출석에 2026-12-12(3일 빠짐)로 부르면 `ClaimedCount`는 2가 된다 (이미 동작)
- [x] [정상] `Attendance.TryClaim` — 2026-12-08에 1칸을 받은 출석에 2026-12-12로 부르면 `LastClaimDate`는 2026-12-12가 된다 (이미 동작)
- [x] [정상] `Attendance.GetStatus` — 2026-12-08에 1칸을 받은 출석에서 2026-12-12로 물으면 `Claimable`이다 (이미 동작)
- [x] [정상] `Attendance.GetStatus` — 2026-12-08에 7칸을 받은 출석에서 2026-12-09로 물으면 `Claimable`이다 (이미 동작)
- [x] [정상] `Attendance.GetCheckedCount` — 2026-12-08에 7칸을 받은 출석에서 2026-12-09로 물으면 0이다
- [x] [정상] `Attendance.GetNextDay` — 2026-12-08에 7칸을 받은 출석에서 2026-12-09로 물으면 1이다
- [x] [정상] `Attendance.TryClaim` — 2026-12-08에 7칸을 받은 출석에 2026-12-09로 부르면 `true`를 돌려준다 (이미 동작)
- [x] [정상] `Attendance.TryClaim` — 2026-12-08에 7칸을 받은 출석에 2026-12-09로 부르면 `ClaimedCount`는 1이 된다
- [x] [정상] `Attendance.TryClaim` — 2026-12-08에 7칸을 받은 출석에 2026-12-09로 부르면 `LastClaimDate`는 2026-12-09가 된다 (이미 동작)
- [x] [정상] `Attendance.GetCheckedCount` — 2026-12-08에 7칸을 받은 출석에서 같은 날(2026-12-08)로 물으면 7이다 (이미 동작)
- [x] [정상] `Attendance.GetCheckedCount` — 2026-12-08에 7칸을 받은 출석에 2026-12-09로 `TryClaim`한 뒤 같은 날(2026-12-09)로 물으면 1이다

### 경계

- [x] [경계] `Attendance.GetStatus` — 2026-12-08 23:59에 1칸을 받은 출석에서 2026-12-09 00:01(자정 직후, `.Date` 적용)로 물으면 `Claimable`이다 (이미 동작)
- [x] [경계] `Attendance.GetCheckedCount` — 2026-12-08 23:59에 7칸을 받은 출석에서 2026-12-09 00:01로 물으면 0이다
- [x] [경계] `Attendance.GetStatus` — 2026-12-08에 7칸을 받은 출석에서 같은 날로 물으면 `ClaimedToday`다 (이미 동작)
- [x] [경계] `Attendance.GetNextDay` — 2026-12-08에 7칸을 받은 출석에서 같은 날로 물으면 1이다(받을 칸 번호는 1~7을 벗어나지 않는다)
- [x] [경계] `Attendance.TryClaim` — 2026-12-08에 7칸을 받은 출석에 같은 날 부르면 `false`를 돌려준다 (이미 동작)
- [x] [경계] `Attendance.TryClaim` — 2026-12-08에 6칸을 받은 출석에 2026-12-09로 부르면 `ClaimedCount`는 7이 된다(한 바퀴 끝 바로 앞) (이미 동작)
- [x] [경계] `Attendance.TryClaim` — 2026-12-08에 7칸을 받은 출석에 2026-12-20(12일 빠짐)로 부르면 `ClaimedCount`는 1이 된다
- [x] [경계] `Attendance.GetStatus` — 마지막 날짜가 2026-12-09(하루 뒤)인 1칸 출석에서 2026-12-08로 물으면 `BlockedFutureDate`다
- [x] [경계] `Attendance.GetCheckedCount` — 마지막 날짜가 2026-12-10인 1칸 출석에서 2026-12-08로 물으면 1이다(`ClaimedToday`와 같은 모습) (이미 동작)
- [x] [경계] `Attendance.GetCheckedCount` — 마지막 날짜가 2026-12-10인 7칸 출석에서 2026-12-08로 물으면 7이다(미래 날짜는 체크를 지우지 않는다) (이미 동작)

### 예외

- [x] [예외] `Attendance.GetStatus` — 2026-12-10에 1칸을 받은 기록이 있는 출석에서 2026-12-08로 물으면 `BlockedFutureDate`다
- [x] [예외] `Attendance.TryClaim` — 2026-12-10에 1칸을 받은 기록이 있는 출석에 2026-12-08로 부르면 `false`를 돌려준다
- [x] [예외] `Attendance.TryClaim` — 2026-12-10에 1칸을 받은 기록이 있는 출석에 2026-12-08로 부른 뒤 `ClaimedCount`는 1 그대로다
- [x] [예외] `Attendance.TryClaim` — 2026-12-10에 1칸을 받은 기록이 있는 출석에 2026-12-08로 부른 뒤 `LastClaimDate`는 2026-12-10 그대로다
- [x] [예외] `Attendance.TryClaim` — 2026-12-10에 7칸을 받은 기록이 있는 출석에 2026-12-08로 부른 뒤 `ClaimedCount`는 7 그대로다(1로 돌아가지 않는다)

## 완료 조건 대조

| 완료 조건 (EditMode) | 맡는 시나리오 |
| --- | --- |
| 2026-12-08에 1칸 + 2026-12-09 `TryClaim` → 2칸, 마지막 날짜 2026-12-09 | 정상 `TryClaim` 12-09 `true`, `ClaimedCount` 2, `LastClaimDate` 12-09 (`GetNextDay` 2, `GetCheckedCount` 1은 더한 것) |
| 2026-12-08에 1칸 + 2026-12-12 `TryClaim` → 2칸 (건너뛰거나 1로 돌아가지 않음) | 정상 `TryClaim` 12-12 `ClaimedCount` 2, `LastClaimDate` 12-12 (`GetStatus` `Claimable`은 더한 것) |
| 2026-12-08 23:59에 1칸 + 2026-12-09 00:01 상태 → `Claimable` | 경계 `GetStatus` 23:59 → 00:01 `Claimable` |
| 2026-12-10 기록 + 2026-12-08 상태·`TryClaim` → `BlockedFutureDate`, `TryClaim` `false`, 아무것도 안 바뀜 | 예외 `GetStatus` `BlockedFutureDate`, `TryClaim` `false`, `ClaimedCount` 그대로, `LastClaimDate` 그대로 (7칸 미래, 하루 뒤 경계, 미래 날짜 체크 칸 수는 더한 것) |
| 2026-12-08에 7칸 + 같은 날 체크 칸 수 → 7 | 정상 `GetCheckedCount` 7 (`ClaimedToday`, `TryClaim` `false`, `GetNextDay` 1은 더한 것) |
| 2026-12-08에 7칸 + 2026-12-09 체크 칸 수와 받을 칸 → 체크 0, 받을 칸 1 | 정상 `GetCheckedCount` 0, `GetNextDay` 1 (자정 직후 0, 빠진 날 뒤 `TryClaim`은 더한 것) |
| 2026-12-08에 7칸 + 2026-12-09 `TryClaim` → 1칸, 마지막 날짜 2026-12-09 | 정상 `TryClaim` `true`, `ClaimedCount` 1, `LastClaimDate` 12-09 (뒤이은 `GetCheckedCount` 1은 더한 것) |

EditMode 완료 조건 7개가 모두 하나 이상의 시나리오에 연결된다. Play로 확인 4개는 시나리오로 만들지 않고 위 `## Play로 확인`에 옮겼다.

## 자율 루프 결과

> 2026-12-08, /tdd-auto-loop로 진행. 화면 연결과 Play 확인도 루프가 했다. 자동으로 확인하지 못한 것만 「사람이 확인할 것」에 남긴다.

| 단계 | 결과 | 비고 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 31개 (정상 16, 경계 10, 예외 5), 이미 동작 18개 |
| Red | OK | 구현 없음 0, 아직 안 함 13, 그 밖 0. 처음부터 통과한 18개는 모두 `(이미 동작)` 표시와 일치 |
| Green | OK | 1번째 시도, 테스트 158개 통과 |
| 화면 연결 | 건너뜀 | Green의 `editor_tasks`가 없었다 |
| 완료 조건 검증 | OK | EditMode 7개 모두 충족 |
| Play 확인 | OK | 4개 모두 통과 |
| Refactor | OK | 1건 중 1건 반영 |
| Play 재확인 | OK | 4개 모두 통과 |

### 화면 연결

없음. 이 이슈는 `Attendance` 엔티티의 날짜 규칙만 바꿨고, 씬·프리팹 연결은 이슈 2·3에서 끝났다.

### Play로 확인한 완료 조건

- [x] 어제 1일차를 받은 기록이 있을 때 창을 열면 1일차에 체크, 2일차에 `Highlight`·`ReadyBg`가 보이고, 받으면 2일차 보상(젬 10)이 들어온다.
  - 근거: 열었을 때 Slot1 `Check`·`DoneCover`, Slot2 `Highlight`·`ReadyBg` 켜짐, 누르기 전 Gem=0, 누른 뒤 Gem=10, `ClaimedCount=2` / 스크린샷 `Logs/tdd-auto-loop/attendance-issue-4/recheck-1.png`
- [x] 어제 7일차를 받은 기록이 있을 때 창을 열면 7칸 체크가 모두 지워지고 1일차를 받을 수 있다.
  - 근거: Slot1~7 `Check`·`DoneCover` 모두 꺼짐, Slot1 `Highlight`·`ReadyBg` 켜짐, `ClaimButton.interactable=True`, 체크 칸 수 0 / 스크린샷 `Logs/tdd-auto-loop/attendance-issue-4/recheck-2.png`
- [x] 오늘 7일차를 받았을 때 창을 닫았다가 다시 열면 7칸이 모두 체크된 채로 보인다.
  - 근거: 7일차 수령으로 Gem +30, `CloseButton` 뒤 `popupActive=False`, 다시 열었을 때 Slot1~7 `Check` 켜짐, `ClaimButton.interactable=False`, `MessageText="내일 다시 와 주세요"` / 스크린샷 `Logs/tdd-auto-loop/attendance-issue-4/recheck-3.png`
- [x] `LastClaimDate`를 내일 날짜로 고쳐 두었을 때 창을 열면 `ClaimButton`을 누를 수 없고 `MessageText`는 "내일 다시 와 주세요"다.
  - 근거: 상태 `BlockedFutureDate`, `ClaimButton.interactable=False`, `MessageText="내일 다시 와 주세요"`, Gem 변화 없음 / 스크린샷 `Logs/tdd-auto-loop/attendance-issue-4/recheck-4.png`
- 날짜는 기기 날짜를 바꾸지 않고 `LastClaimDate` 키를 어제·내일로 바꿔 만들었다.

### 사람이 확인할 것

없음. Play 항목 4개를 모두 자동으로 확인했다.

### 검증이 남긴 것

- 경계 빈 곳(테스트 없음)
  - 7칸 미래 날짜에서 `TryClaim` 뒤 `LastClaimDate`가 그대로인지
  - 6칸(7칸 미만) 마지막 날짜가 과거일 때 `GetCheckedCount`가 0이 아니라 6인지(0으로 지우는 규칙이 7칸에만 적용되는지)
  - 7칸 미래 날짜에서 `GetNextDay`가 1인지
- 더할 시나리오
  - [ ] [경계] `Attendance.GetCheckedCount` — 2026-12-08에 6칸을 받은 출석에서 2026-12-09로 물으면 6이다(0으로 지우는 규칙은 7칸에만 적용된다)
  - [ ] [경계] `Attendance.TryClaim` — 2026-12-10에 7칸을 받은 기록이 있는 출석에 2026-12-08로 부른 뒤 `LastClaimDate`는 2026-12-10 그대로다
  - [ ] [경계] `Attendance.GetNextDay` — 2026-12-08에 6칸을 받은 출석에서 2026-12-09로 물으면 7이다
  - [ ] [정상] `Attendance.TryClaim` — 2026-12-08에 7칸을 받은 출석에 2026-12-09로 부르고 이어서 2026-12-10으로 다시 부르면 `ClaimedCount`는 2가 된다(새 바퀴가 이어진다)
