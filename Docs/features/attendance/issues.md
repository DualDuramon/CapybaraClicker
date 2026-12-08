# 출석체크 이슈 분해

> 기준 문서: [prd.md](prd.md), [spec-fixed.md](spec-fixed.md)

## 원칙

- 이슈 하나가 Domain → Repository → Manager → UseCase → UI를 필요한 만큼 관통한다. 계층별로 나누지 않는다.
- 이슈 하나만 끝내도 Play에서 보여 줄 수 있는 동작이 있다.
- 뒤 이슈는 앞 이슈의 결과 위에 쌓는다. 번호 순서대로 진행한다.
- 완료 조건은 Given-When-Then으로 쓴다.
  - **EditMode 테스트**: `Assets/01_Scripts/Tests/Editor/Attendance`에 테스트로 만든다.
  - **Play로 확인**: 테스트로 확인할 수 없어 Play 모드에서 직접 확인한다. 싱글톤 매니저, 씬 연결, 화면 표시, 연출이 여기에 든다.

## 순서

| # | 제목 | 보여 줄 수 있는 동작 | 앞 이슈에서 쓰는 것 |
| --- | --- | --- | --- |
| 1 | 출석 창을 열어 7일 보상 보기 | HUD 버튼으로 창을 열고 7칸 보상을 보고 닫는다 | — |
| 2 | 오늘 보상 받기 | 1일차를 받으면 재화가 오르고 체크가 표시된다 | 테이블, 매니저, 창, 칸 |
| 3 | 출석 기록 저장 | 게임을 다시 켜도 받은 칸과 오늘 받은 사실이 남는다 | 엔티티, 매니저의 수령 |
| 4 | 다음 날 이어 받기와 7칸 바퀴 | 날짜가 바뀌면 다음 칸을 받고, 7칸 뒤 1일차로 돌아간다 | 엔티티, 저장 |
| 5 | 레드닷, 자동 열기, 자정 갱신 | 받을 보상이 있으면 레드닷이 켜지고 창이 자동으로 열린다 | 매니저 상태와 이벤트 |
| 6 | 수령 연출 | 받는 순간 칸과 창에 연출이 재생된다 | 수령 유스케이스 결과 |

---

## 이슈 1. 출석 창을 열어 7일 보상 보기

### 설명

HUD의 출석 버튼으로 출석 창을 열고, 1~7일차 칸마다 보상(종류 아이콘과 양)을 보여 준다. 아직 수령은 없다.

- 4.Domain
  - `AttendanceReward`(`[Serializable]`, `_currencyType`, `_amount`)
  - `AttendanceRewardTableSO`(`List<AttendanceReward>`, Create 메뉴)
- `Assets/07_Data/AttendanceRewardTable.asset`: 젬 10, 젬 10, 골드 100, 골드 100, 골드 200, 젬 10, 젬 30
- 3.Manager: `AttendanceManager : SingletonBehaviour<AttendanceManager>`
  - 테이블을 `[SerializeField]`로 든다.
  - `Awake`에서 테이블을 검사한다(ADR-6).
  - `GetReward(int day)`는 `Currency`를 돌려준다.
  - GameScene의 Manager 묶음 아래에 둔다.
- 1.Presentation(`Assets/01_Scripts/UI/Attendance`)
  - `UI_AttendanceButton`: `AttendanceButton`을 누르면 창을 연다.
  - `UI_AttendancePopup`: `CloseButton`으로 닫는다.
  - `UI_AttendanceSlot` ×7: `Day`, `Coin`(`UI_ic_gold`/`UI_ic_gem`), `Amount`를 채운다.
  - 한글 문구에는 `ONE-Mobile-POP SDF`를 쓴다.
- 프리팹의 `ReadyBg`가 7칸 중 6칸에만 있다. 이슈를 시작할 때 프리팹을 보완할지, 코드에서 `null`을 허용할지 정한다(ADR-7).

### 완료 조건

**EditMode 테스트**

- Given 재화 종류 젬, 양 10인 `AttendanceReward`가 있을 때
  When 보상을 `Currency`로 바꾸면
  Then `new Currency(CurrencyType.Gem, 10)`과 같다.

**Play로 확인**

- Given GameScene에 로그인한 상태로 들어왔을 때
  When HUD의 `AttendanceButton`을 누르면
  Then 출석 창이 열린다.
- Given 출석 창이 열려 있을 때
  When 칸을 보면
  Then 1~7일차 칸에 `Day`가 적혀 있다. 보상 종류에 맞는 아이콘(골드 `UI_ic_gold`, 젬 `UI_ic_gem`)과 표의 양이 보인다.
- Given 출석 창이 열려 있을 때
  When `CloseButton`을 누르면
  Then 창이 닫힌다.
- Given 출석 창이 열려 있을 때
  When 창 바깥을 누르면
  Then 창이 닫히지 않는다.
- Given 테이블이 6줄, 양이 0, 재화 종류가 `Ruby`, 테이블 미연결 가운데 하나일 때
  When Play를 시작하면
  Then `AttendanceManager.Awake`에서 무엇이 잘못됐는지 적힌 예외가 Console에 난다.

---

## 이슈 2. 오늘 보상 받기

### 설명

출석 창에서 "보상 수령"을 누르면 오늘 칸의 보상을 받는다. 이 이슈는 처음 출석하는 경우(0칸)와 같은 날 두 번 누르는 경우까지만 다룬다. 저장은 이슈 3에서 한다.

- 4.Domain
  - `Attendance` 엔티티: `_claimedCount`, `_lastClaimDate`, 생성자 불변식
  - `IReadOnlyAttendance`
  - `AttendanceStatus`(`Claimable`, `ClaimedToday`, `BlockedFutureDate`)
  - 판정 메서드 `GetStatus(today)`, `TryClaim(today)`, `GetNextDay(today)`, `GetCheckedCount(today)`
  - `IClock`
- 5.Repository: `SystemClock`(기기 로컬 시각)
- 3.Manager
  - `AttendanceManager`가 `Awake`에서 엔티티(0칸, 날짜 없음)와 `SystemClock`을 만든다.
  - 읽기용 `Get()`, `GetStatus()`, `GetNextDay()`, `GetCheckedCount()`를 연다.
  - `TryClaim()`은 수령에 성공하면 `OnAttendanceChanged(IReadOnlyAttendance)`를 일으킨다.
- 2.UseCase: `ClaimAttendanceRewardUseCase`
  - `CanExecute`: 수령할 수 있는지, 재화 한도를 넘지 않는지 확인한다.
  - `Execute`: 보상 읽기 → 출석 기록 → 재화 지급(ADR-5)
- 1.Presentation
  - `UI_AttendancePopup`: `ClaimButton`의 활성화, `MessageText`, 칸 상태를 그린다. `OnAttendanceChanged`를 구독한다.
  - `UI_AttendanceSlot`
    - 받을 칸: `Highlight`·`ReadyBg`
    - 받은 칸: `Check`·`DoneCover`

### 완료 조건

**EditMode 테스트**

- Given 0칸, 날짜 없음인 출석이 있을 때
  When 2026-12-08로 상태를 물으면
  Then `Claimable`이고 받을 칸은 1이다.
- Given 0칸, 날짜 없음인 출석이 있을 때
  When 2026-12-08로 `TryClaim`하면
  Then `true`를 돌려준다. 1칸, 마지막 날짜 2026-12-08이 되고, 상태는 `ClaimedToday`다.
- Given 2026-12-08에 1칸을 받은 출석이 있을 때
  When 같은 날 다시 `TryClaim`하면
  Then `false`를 돌려주고 칸 수와 날짜는 그대로다.
- Given 2026-12-08에 1칸을 받은 출석이 있을 때
  When 같은 날 체크해 보일 칸 수를 물으면
  Then 1이다.
- Given 받은 칸 수 -1 또는 8, 받은 칸 수 0인데 날짜 있음, 받은 칸 수 1 이상인데 날짜 없음 가운데 하나일 때
  When `Attendance`를 만들면
  Then 예외가 난다.

**Play로 확인**

- Given 오늘 받을 수 있는 상태에서 출석 창을 열었을 때
  When 창을 보면
  Then 1일차 칸에 `Highlight`·`ReadyBg`가 켜져 있다. `ClaimButton`을 누를 수 있고, `MessageText`는 "오늘의 보상을 받으세요!"다.
- Given 그 상태에서
  When `ClaimButton`을 누르면
  Then HUD의 젬이 10 오른다. 1일차 칸에 `Check`·`DoneCover`가 켜지고, 창은 열려 있다. `ClaimButton`은 누를 수 없게 바뀌고, `MessageText`는 "내일 다시 와 주세요"가 된다.
- Given 오늘 이미 받은 상태에서
  When 창을 닫았다가 다시 열면
  Then 받은 칸 체크와 비활성 버튼이 그대로 보인다.
- Given 받을 재화의 잔액을 PlayerPrefs에서 표현 한계 근처로 바꿔 두었을 때
  When 출석 창을 열면
  Then `ClaimButton`을 누를 수 없고, 출석 기록도 재화도 바뀌지 않는다.

---

## 이슈 3. 출석 기록 저장

### 설명

받은 칸 수와 마지막 날짜를 계정별 PlayerPrefs에 저장해, 게임을 다시 켜도 기록이 남게 한다.

- 4.Domain: `IAttendanceRepository { Save(Attendance); Load(); }`
- 5.Repository: `PlayerPrefsAttendanceRepository(string email)`
  - 키 `{이메일}_Attendance_ClaimedCount`, `{이메일}_Attendance_LastClaimDate`
  - 날짜는 `yyyy-MM-dd`, InvariantCulture로 쓴다.
  - `Save` 안에서 `PlayerPrefs.Save()`를 부른다(ADR-4).
  - 깨진 값은 경고를 남기고 0칸, 날짜 없음으로 불러온다.
- 3.Manager
  - `AttendanceManager.Awake`에서 로그인을 확인한다. 로그인하지 않았으면 경고를 남기고 LoginScene을 연다.
  - 이메일로 저장소를 만들어 불러온다.
  - `TryClaim()`이 성공하면 저장한다.

### 완료 조건

**EditMode 테스트**

- 테스트 전용 이메일을 쓰고, 테스트가 끝나면 그 키를 지운다.
- Given 저장된 키가 없을 때
  When `Load`하면
  Then 0칸, 날짜 없음이다.
- Given 3칸, 2026-12-08인 출석을 `Save`했을 때
  When 같은 이메일로 `Load`하면
  Then 3칸, 2026-12-08이다.
- Given 같은 기록을 이메일 A로 저장했을 때
  When 이메일 B로 `Load`하면
  Then 0칸, 날짜 없음이다.
- Given 저장된 칸 수가 9, 날짜가 "abc", 칸 수 2인데 날짜 키 없음 가운데 하나일 때
  When `Load`하면
  Then 경고 로그가 남고(`LogAssert.Expect`) 0칸, 날짜 없음이다.
- Given 이메일이 빈 문자열일 때
  When 저장소를 만들면
  Then 예외가 난다.

**Play로 확인**

- Given 오늘 1일차를 받았을 때
  When Play를 멈췄다가 다시 시작해 로그인하고 창을 열면
  Then 1일차에 체크가 있고, `ClaimButton`은 누를 수 없다.
- Given 수령 직후일 때
  When 에디터를 강제로 종료하고 다시 열면
  Then 출석 기록이 남아 있다.
- Given 계정 A로 1일차를 받았을 때
  When 계정 B로 로그인해 창을 열면
  Then B는 1일차를 받을 수 있는 상태다.
- Given 로그인하지 않았을 때
  When GameScene을 바로 Play하면
  Then 경고가 남고 LoginScene이 열린다.

---

## 이슈 4. 다음 날 이어 받기와 7칸 바퀴

### 설명

날짜가 바뀌면 다음 칸을 받는다. 빠진 날이 있어도 칸은 이어진다. 7일차를 받은 다음 출석에서 1일차로 돌아간다. 마지막 날짜가 미래면 막는다. 이 규칙은 `Attendance` 엔티티에 넣고, 화면은 이슈 2의 표시를 그대로 쓴다.

- 4.Domain: `Attendance`에 다음 규칙을 넣는다.
  - 날짜 비교로 다음 칸을 받는다.
  - 7칸 뒤 1칸으로 돌아간다.
  - 마지막 날짜가 미래면 `BlockedFutureDate`다.
  - 7칸을 받은 당일과 다음 날의 `GetCheckedCount`가 다르다.
- 1.Presentation
  - `BlockedFutureDate`일 때는 "오늘 이미 받음"과 같은 모습으로 그린다.
  - 7칸을 받은 다음 날에는 체크를 모두 지운 상태로 그린다.

### 완료 조건

**EditMode 테스트**

- Given 2026-12-08에 1칸을 받은 출석이 있을 때
  When 2026-12-09로 `TryClaim`하면
  Then 2칸, 마지막 날짜 2026-12-09가 된다.
- Given 2026-12-08에 1칸을 받은 출석이 있을 때
  When 2026-12-12로 `TryClaim`하면
  Then 2칸이 된다. 빠진 날 때문에 1로 돌아가거나 칸을 건너뛰지 않는다.
- Given 2026-12-08 23:59에 1칸을 받은 출석이 있을 때
  When 2026-12-09 00:01(`.Date` 적용)로 상태를 물으면
  Then `Claimable`이다.
- Given 2026-12-10에 받은 기록이 있을 때
  When 2026-12-08로 상태를 묻거나 `TryClaim`하면
  Then `BlockedFutureDate`이고, `TryClaim`은 `false`를 돌려주며 아무것도 바뀌지 않는다.
- Given 2026-12-08에 7칸을 받은 출석이 있을 때
  When 같은 날 체크해 보일 칸 수를 물으면
  Then 7이다.
- Given 2026-12-08에 7칸을 받은 출석이 있을 때
  When 2026-12-09로 체크해 보일 칸 수와 받을 칸을 물으면
  Then 체크는 0, 받을 칸은 1이다.
- Given 2026-12-08에 7칸을 받은 출석이 있을 때
  When 2026-12-09로 `TryClaim`하면
  Then 1칸, 마지막 날짜 2026-12-09가 된다.

**Play로 확인**

- 날짜는 Windows 날짜를 바꾸거나, PlayerPrefs의 `LastClaimDate`를 과거로 고쳐서 바꾼다.
- Given 어제 1일차를 받은 기록이 있을 때
  When 창을 열면
  Then 1일차에 체크, 2일차에 `Highlight`·`ReadyBg`가 보인다. 받으면 2일차 보상(젬 10)이 들어온다.
- Given 어제 7일차를 받은 기록이 있을 때
  When 창을 열면
  Then 7칸 체크가 모두 지워지고 1일차를 받을 수 있다.
- Given 오늘 7일차를 받았을 때
  When 창을 닫았다가 다시 열면
  Then 7칸이 모두 체크된 채로 보인다.
- Given `LastClaimDate`를 내일 날짜로 고쳐 두었을 때
  When 창을 열면
  Then `ClaimButton`을 누를 수 없고 `MessageText`는 "내일 다시 와 주세요"다.

---

## 이슈 5. 레드닷, 자동 열기, 자정 갱신

### 설명

받을 보상이 있으면 HUD에 알리고, 게임에 들어오면 창을 한 번 자동으로 연다. 플레이 중 자정이 지나면 화면을 수령 가능 상태로 갱신한다.

- 3.Manager: `AttendanceManager.Update`에서 `_clock.Now.Date`를 마지막으로 본 날짜와 비교한다. 바뀌었으면 `OnAttendanceChanged`를 일으킨다.
- 1.Presentation: `UI_AttendanceButton`
  - `OnAttendanceChanged`를 구독해 `RedDot`을 켜고 끈다.
  - `Start`에서 받을 수 있으면 창을 한 번 연다.

### 완료 조건

**EditMode 테스트**

- 없음. 날짜 판정은 이슈 2·4의 테스트로 이미 확인했다. 이 이슈의 동작은 매니저의 `Update`, 씬 시작 시점, 화면 표시라서 모두 Play로 확인한다.

**Play로 확인**

- Given 오늘 받을 보상이 있을 때
  When GameScene에 들어오면
  Then 출석 창이 한 번 자동으로 열리고, HUD의 `RedDot`이 켜져 있다.
- Given 오늘 이미 받았을 때
  When GameScene에 들어오면
  Then 출석 창이 열리지 않고 `RedDot`은 꺼져 있다.
- Given `RedDot`이 켜져 있을 때
  When 보상을 받으면
  Then `RedDot`이 꺼진다.
- Given `LastClaimDate`가 미래라 막혔을 때
  When GameScene에 들어오면
  Then `RedDot`은 꺼져 있고 창은 자동으로 열리지 않는다.
- Given 오늘 받은 뒤 출석 창을 열어 둔 채 Windows 시각을 자정 직전으로 맞췄을 때
  When 자정이 지나면
  Then `RedDot`이 켜진다. 열린 창은 다음 칸을 받을 수 있는 상태로 바뀌지만, 창이 새로 자동으로 열리지는 않는다.
- Given 자정 직전에 창을 열어 두었을 때
  When 자정이 지난 뒤 `ClaimButton`을 누르면
  Then 누른 시점의 날짜로 판단해 오늘 칸을 받는다.

---

## 이슈 6. 수령 연출

### 설명

보상을 받는 순간 받은 칸과 창에 연출을 재생한다. 연출은 수령 버튼을 누른 UI가 `ClaimAttendanceRewardUseCase.Execute`의 결과로 직접 재생한다. 매니저 이벤트로 재생하지 않는다(ADR-7).

- 1.Presentation
  - `UI_AttendancePopup`: `Execute`가 `true`일 때 창의 `Confetti`·`FxRays`·`FxGlow`·`FxSparkle`를 재생한다.
  - `UI_AttendanceSlot`: 받은 칸의 `Sparkle`을 재생하는 메서드를 연다.
- `Assets/04_Animation`의 클립과 Animator Controller는 고치지 않는다. 이미 있는 연출 오브젝트를 켜고 재생만 한다.

### 완료 조건

**EditMode 테스트**

- 없음. 연출 재생은 화면 동작이라 Play로 확인한다.

**Play로 확인**

- Given 오늘 받을 수 있는 상태에서 창이 열려 있을 때
  When `ClaimButton`을 누르면
  Then 받은 칸의 `Sparkle`과 창의 `Confetti`·`FxRays`·`FxGlow`·`FxSparkle`가 재생된다.
- Given 오늘 이미 받은 상태일 때
  When 창을 열면
  Then 연출은 재생되지 않는다.
- Given 창이 열린 채로 자정이 지나 화면이 갱신될 때
  When 갱신만 일어나면
  Then 연출은 재생되지 않는다.
- Given 수령 연출이 재생되는 중일 때
  When `CloseButton`으로 닫았다가 다시 열면
  Then 연출이 남아 있지 않고 받은 칸 체크만 보인다.
