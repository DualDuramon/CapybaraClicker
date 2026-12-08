# 출석체크 PRD

> 기준 문서: [spec-fixed.md](spec-fixed.md)

## 1. 개요

### 목적

플레이어가 매일 게임에 들어올 이유를 만든다. 출석한 날을 누적해 세고, 7일을 한 바퀴로 정해진 보상(골드·젬)을 준다.

### 핵심 동작

- 하루에 한 번, 출석 창의 "보상 수령"을 눌러야 출석으로 인정한다.
- 빠진 날이 있어도 칸은 초기화되지 않는다(누적 출석).
- 7일차를 받은 다음 출석에서 1일차로 돌아가며, 보상은 매 바퀴 같다.
- 날짜는 기기 로컬 시각의 자정을 기준으로 바뀐다.

### 성공 기준

- TODO

## 2. 사용자 스토리

| # | 사용자는 | ~하고 싶다 | 왜냐하면 | 수용 기준 |
| --- | --- | --- | --- | --- |
| US-1 | 플레이어로서 | 게임에 들어오자마자 오늘 받을 출석 보상을 보고 싶다 | 놓치지 않고 받기 위해 | 오늘 받을 보상이 있으면 GameScene 진입 직후 출석 창이 한 번 자동으로 열린다. 이미 받았으면 열리지 않는다. |
| US-2 | 플레이어로서 | HUD에서 받을 보상이 있는지 한눈에 알고 싶다 | 창을 열어 보지 않고도 알 수 있도록 | 받을 보상이 있으면 `RedDot`이 켜지고, 받으면 꺼진다. |
| US-3 | 플레이어로서 | 7일 동안 받을 보상을 미리 보고 싶다 | 다음에 무엇을 받는지 기대할 수 있도록 | 출석 창에 1~7일차 칸과 칸별 보상(종류 아이콘·양)이 보인다. |
| US-4 | 플레이어로서 | 버튼 한 번으로 오늘 보상을 받고 싶다 | 간단하게 출석하기 위해 | "보상 수령"을 누르면 재화가 지급되고, 그 칸에 체크와 연출이 표시되며, 버튼은 누를 수 없게 바뀐다. |
| US-5 | 바쁜 플레이어로서 | 며칠 빠져도 진행이 초기화되지 않기를 원한다 | 매일 접속하지 못해도 손해 보지 않도록 | 빠진 날이 있어도 다음 칸 하나를 받는다. 1일차로 돌아가지 않는다. |
| US-6 | 플레이어로서 | 플레이 중 자정이 지나면 바로 다음 보상을 받고 싶다 | 게임을 껐다 켜지 않아도 되도록 | 날짜 변경을 감지해 `RedDot`과 열린 출석 창이 수령 가능 상태로 갱신된다. |
| US-7 | 플레이어로서 | 앱이 수령 도중 꺼져도 보상 기록이 꼬이지 않기를 원한다 | 같은 칸을 두 번 받거나 기록이 사라지지 않도록 | 출석을 먼저 기록·저장한 뒤 재화를 지급한다. |

## 3. 기술 결정

> 모든 결정의 상태: 채택 (2026-12-08). 폴더 구조와 계층 규칙은 `.claude/rules/outgame.md`를 따른다.

### ADR-1: 출석 상태 모델 (엔티티)

- **Context**
  - 출석 상태(이번 바퀴에서 받은 칸 수, 마지막으로 받은 날짜)와 수령 규칙(같은 날 거절, 미래 날짜 거절, 7칸 뒤 1칸으로 돌아감)을 어디에 어떤 모양으로 둘지 정해야 한다.
  - 아웃게임 구조에는 엔티티(Upgrade), 값 객체(Currency), 외부 서비스(Account의 `IAuthService`) 세 가지 선례가 있다.
- **Decision**: 출석 상태를 4.Domain의 엔티티 `Attendance`로 둔다.
  - 필드: `_claimedCount`(0~7), `_lastClaimDate`(`DateTime?`, 날짜만 쓴다).
  - 불변식: 생성자에서 검사한다. 받은 칸 수는 0~7이고, 0칸일 때만 날짜가 없다.
  - 판정: `GetStatus(DateTime today)`는 `AttendanceStatus`를 돌려준다.
    - 값은 `Claimable`, `ClaimedToday`, `BlockedFutureDate` 셋이다.
    - 오늘 날짜는 매개변수로 받고, 엔티티는 시계를 모른다.
  - 변경: `TryClaim(DateTime today)`로만 바꾼다. 받을 수 없으면 아무것도 바꾸지 않고 `false`를 돌려준다. 7칸을 채운 뒤 수령하면 1칸이 된다.
  - 화면용 계산
    - `GetNextDay(today)`: 받을 칸 번호(1~7).
    - `GetCheckedCount(today)`: 체크해 보일 칸 수. 7칸을 받은 당일은 7, 다음 날부터는 0이다.
  - 밖에는 읽기 전용 인터페이스 `IReadOnlyAttendance`로만 내보낸다.
- **Alternatives**
  - 값 객체 `readonly struct AttendanceRecord` + 순수 판정 함수
    - 장점: 계정당 하나인 "기록"에 잘 맞고 테스트가 가장 단순하다.
    - 버린 이유: 상태를 바꾸는 규칙을 Upgrade처럼 엔티티 메서드(`TryClaim`)에 모아 두는 편이 팀이 이미 익힌 흐름(Manager → 엔티티 `TryXxx` → 저장 → 이벤트)과 같다.
  - 판정 서비스 `IAttendanceService` + `LocalAttendanceService`
    - 장점: 서버 판정으로 바꿀 때 고칠 곳이 한 자리다.
    - 버린 이유: 규칙이 5.Repository 쪽으로 넘어가 "도메인 규칙은 4.Domain, 저장소는 Save/Load만"이라는 계층 규칙과 부딪힌다. 규칙이 PlayerPrefs와 한 클래스에 묶여 EditMode 테스트도 어렵다.
- **Consequences**
  - Upgrade와 같은 구조라 매니저, 저장소, 유스케이스를 같은 방식으로 쌓을 수 있다.
  - 규칙 테스트는 엔티티를 원하는 상태와 날짜로 만들어 `GetStatus`/`TryClaim`을 부르면 되므로 시계 가짜 구현이 필요 없다. 4.Domain을 고치면 기존 Stop 훅이 EditMode 테스트를 돌린다.
  - 출석은 계정당 하나뿐이라 "종류가 같으면 같은 객체"라는 엔티티 정의를 적용할 대상이 없다. `IEquatable`은 구현하지 않고, 식별자는 저장소가 쥔 계정(이메일)으로 본다.
  - 상태가 바뀌는 객체이므로 매니저는 원본을 밖에 내주지 않고 `IReadOnlyAttendance`만 내준다.
  - 서버가 시각만이 아니라 수령 자체를 검증하게 되면 매니저의 수령 흐름을 다시 짜야 한다(ADR-3).

### ADR-2: 출석 방식 (누적 vs 연속)

- **Context**: 매일 들어오지 못하는 플레이어도 손해 보지 않게 하면서, 하루 한 번이라는 리듬은 지켜야 한다.
- **Decision**
  - 출석한 날마다 다음 칸을 하나 채우는 누적 방식으로 한다.
  - 빠진 날이 있어도 1일차로 돌아가지 않고, 건너뛴 날 몫을 몰아 받지도 않는다.
  - 7일차를 받은 다음 출석에서 1일차로 돌아가며, 보상은 매 바퀴 같다.
- **Alternatives**
  - 연속 출석 (하루라도 빠지면 1일차로 돌아감): 접속 압박이 크고, 빠진 플레이어가 7일차 보상에 닿기 어렵다.
  - 달력 고정 (요일·날짜마다 칸이 정해짐): 빠진 날의 칸이 영영 비어 손해가 생기고, 바퀴의 시작 시점을 따로 관리해야 한다.
- **Consequences**
  - 상태가 받은 칸 수와 마지막 날짜 두 값으로 끝난다. 빠진 날 수를 셀 필요가 없다.
  - 7칸을 받은 당일과 다음 날의 표시가 다르다. 저장 값은 다음 수령 때까지 7로 두고, 표시는 오늘 날짜로 계산한다(ADR-1의 `GetCheckedCount`).
  - 연속 출석 보너스는 이 방식과 맞지 않으므로 범위 밖으로 둔다.

### ADR-3: 현재 시각 공급 방식 (시계 인터페이스)

- **Context**
  - 오늘 날짜를 `DateTime.Now`로 바로 읽으면 테스트에서 날짜를 바꿀 수 없다.
  - 나중에 서버 시각으로 바꿀 때 고칠 곳이 흩어진다.
- **Decision**
  - 4.Domain에 `IClock { DateTime Now { get; } }`를 두고, 5.Repository에 기기 로컬 시각을 돌려주는 `SystemClock`을 둔다.
  - `AttendanceManager`가 `Awake`에서 `SystemClock`을 한 번 만들고, 판정할 때마다 `_clock.Now.Date`를 엔티티에 넘긴다.
  - 날짜 비교는 `DateTime.Date`로 한다. Unity의 .NET Standard 2.1에는 `DateOnly`가 없다.
  - 수령할 수 있는지는 버튼을 누르는 순간의 시계 값으로 판단한다.
- **Alternatives**
  - `DateTime.Now`를 직접 읽음: 가장 단순하지만 테스트와 서버 전환이 어렵다.
  - 엔티티가 `IClock`을 받음: 엔티티가 바깥 의존을 들게 되고, 규칙 테스트마다 가짜 시계를 만들어야 한다.
- **Consequences**
  - 서버 시각으로 바꿀 때는 `ServerClock : IClock`을 추가하고 매니저 `Awake`의 한 줄만 바꾼다.
    - 서버 호출은 비동기이므로 `ServerClock`은 로그인 때 받은 서버 시각과의 차이를 들고 `Now`를 동기로 돌려주는 모양이 된다.
  - 서버가 수령 자체를 판정하게 하려면 시계 교체로는 부족하다. 매니저의 `TryClaim`이 서버 응답을 기다리도록 바꿔야 한다.
  - 시계를 되돌려 마지막 날짜가 미래가 되면 `BlockedFutureDate`로 막는다. 로컬 시각을 믿는 한 이 이상의 조작 방지는 하지 않는다.

### ADR-4: 출석 데이터 저장소와 키 구조

- **Context**: 출석 기록은 계정마다 따로 남아야 하고, 재화·업그레이드와 같은 방식으로 저장돼야 한다.
- **Decision**
  - 4.Domain에 `IAttendanceRepository { void Save(Attendance attendance); Attendance Load(); }`를 둔다.
  - 5.Repository에 `PlayerPrefsAttendanceRepository(string email)`를 둔다.
  - 키
    - `{이메일}_Attendance_ClaimedCount`: int
    - `{이메일}_Attendance_LastClaimDate`: `yyyy-MM-dd`, `CultureInfo.InvariantCulture`
  - 불러오기
    - 키가 없으면 0칸, 날짜 없음으로 만든다.
    - 값이 깨졌으면 경고를 남기고 0칸, 날짜 없음으로 만든다. 깨진 경우는 칸 수가 범위 밖, 날짜를 읽을 수 없음, 칸 수와 날짜 유무가 불변식에 맞지 않음이다.
  - `Save`는 두 키를 쓰고 바로 `PlayerPrefs.Save()`를 불러 디스크에 기록한다.
- **Alternatives**
  - 두 값을 JSON 문자열 하나로 저장: 원자적으로 쓸 수 있지만 다른 저장소와 키 모양이 달라진다. PlayerPrefs의 `Save()`가 두 키를 함께 기록하므로 얻는 것이 적다.
  - 디스크 기록을 Unity 종료 시점에 맡김 (재화·업그레이드 저장소 방식): 수령 직후 앱이 강제로 꺼지면 출석 기록이 사라져 같은 칸을 다시 받을 수 있다.
- **Consequences**
  - 출석 저장소만 `Save` 안에서 `PlayerPrefs.Save()`를 부른다. 다른 저장소와 다른 점이므로 클래스 주석에 이유를 적는다.
  - 로그인하지 않았으면 이메일이 없어 저장소를 만들 수 없다. 다른 매니저처럼 경고를 남기고 LoginScene을 연다.

### ADR-5: 수령 처리 순서 (기록 먼저, 지급 나중)

- **Context**
  - 수령은 출석 기록(출석 도메인)과 재화 지급(재화 도메인)이 함께 일어나는 일이다.
  - 매니저끼리는 서로 참조하지 않는다.
  - 도중에 앱이 꺼져도 같은 칸을 두 번 받으면 안 된다.
- **Decision**: 2.UseCase에 `ClaimAttendanceRewardUseCase`를 둔다.
  - `CanExecute()`
    - `AttendanceManager`의 상태가 `Claimable`인지 본다.
    - 받을 칸의 보상을 더해도 `CurrencyManager`의 잔액이 유한한지 확인한다.
  - `Execute()`는 아래 순서로 처리한다.
    1. `CanExecute`를 다시 확인한다.
    2. 받을 칸의 보상을 먼저 읽어 둔다.
    3. `AttendanceManager.TryClaim()`으로 출석을 기록하고 저장한다.
    4. `CurrencyManager.TryAddCurrency`로 재화를 준다.
  - 실패하면 아무것도 바꾸지 않고 `false`를 돌려준다.
- **Alternatives**
  - 재화를 먼저 주고 출석을 나중에 기록: 그 사이에 앱이 꺼지면 다음 실행에서 같은 칸을 또 받는다.
  - `AttendanceManager`가 `CurrencyManager`를 직접 부름: "Manager끼리는 서로 참조하지 않는다"를 어긴다.
- **Consequences**
  - 출석 기록과 재화 지급 사이에 앱이 꺼지면 그 칸의 보상을 잃는다. 두 번 받는 것보다 덜 나쁜 쪽을 고른 것이다.
  - 재화 한도 초과는 `CanExecute`에서 미리 거르므로, 3단계 뒤에 4단계가 실패하는 경우는 생기지 않는 것이 정상이다. 그래도 실패하면 오류 로그를 남긴다.
  - 화면은 `CanExecute`로 `ClaimButton`의 활성화를 정하고, `Execute`가 `true`일 때만 연출을 재생한다.

### ADR-6: 보상 테이블 형식 (ScriptableObject)

- **Context**: 보상 값은 기획이 코드 수정 없이 바꿀 수 있어야 하고, 잘못 넣은 값은 플레이 전에 드러나야 한다.
- **Decision**
  - 4.Domain에 `[Serializable] AttendanceReward`(`_currencyType`, `_amount`)와 `AttendanceRewardTableSO`(`List<AttendanceReward>`)를 둔다.
  - 에셋은 `Assets/07_Data/AttendanceRewardTable.asset`에 7줄로 만든다.
  - `AttendanceManager`가 테이블을 `[SerializeField]`로 들고, `Awake`에서 검사한다. 아래 중 하나라도 맞지 않으면 예외를 던진다.
    - 테이블이 연결돼 있다.
    - 정확히 7줄이다.
    - 재화 종류는 `Gold` 또는 `Gem`이다.
    - 양은 0보다 큰 유한한 수다.
  - n일차 보상은 `AttendanceManager.GetReward(int day)`로 읽고, `Currency` 값으로 돌려준다.
- **Alternatives**
  - 코드에 상수 배열: 기획 값이 코드에 섞이고, 바꿀 때마다 빌드가 필요하다.
  - JSON·CSV 파일: Inspector 편집과 기존 `UpgradeSpecTableSO` 방식을 잃는다.
- **Consequences**
  - `UpgradeSpecTableSO`와 같은 방식이라 Create 메뉴와 Inspector 편집 흐름이 같다.
  - `CurrencyType`에는 `Ruby`도 있지만 출석 보상으로는 막는다. 루비 보상을 넣으려면 검사와 아이콘 매핑을 함께 고친다.
  - 테스트에서는 `UpgradeTests`처럼 `JsonUtility`로 `AttendanceReward`를 만든다.

### ADR-7: 매니저와 UI의 연결 (이벤트 구독)

- **Context**
  - 화면은 수령, 날짜 변경, 게임 시작 세 경우에 갱신돼야 한다.
  - 매니저는 UI를 모르고, UI는 `Update`에서 Refresh하지 않는다.
- **Decision**
  - `AttendanceManager : SingletonBehaviour<AttendanceManager>`
    - `Awake`에서 저장소를 만들고 상태를 불러온다.
    - 상태가 바뀌면 `event Action<IReadOnlyAttendance> OnAttendanceChanged`를 일으킨다.
    - 읽기용 메서드 `Get()`, `GetStatus()`, `GetNextDay()`, `GetCheckedCount()`, `GetReward(day)`를 연다. 날짜가 필요한 것은 매니저가 시계로 채운다.
    - 바꾸는 메서드는 `TryClaim()` 하나다. 바뀐 것이 없으면 저장도 알림도 하지 않는다.
  - 자정 감지: `AttendanceManager.Update`에서 `_clock.Now.Date`를 마지막으로 본 날짜와 비교하고, 바뀌었으면 `OnAttendanceChanged`를 일으킨다.
  - 1.Presentation(`Assets/01_Scripts/UI/Attendance`)
    - `UI_AttendanceButton`(HUD): `AttendanceButton`으로 창을 열고 `RedDot`을 켜고 끈다. `Start`에서 받을 수 있으면 창을 한 번 자동으로 연다.
    - `UI_AttendancePopup`
      - 7칸, `ClaimButton`, `MessageText`, `CloseButton`을 맡는다.
      - 수령 성공 시 `Confetti`·`FxRays`·`FxGlow`·`FxSparkle`를 재생한다.
    - `UI_AttendanceSlot` ×7
      - `Day`, `Coin`(`UI_ic_gold`/`UI_ic_gem`), `Amount`, `Check`, `DoneCover`, `Highlight`, `ReadyBg`, `Sparkle`을 맡는다.
  - 모두 `Start`에서 구독하고 `OnDestroy`에서 해제한다.
- **Alternatives**
  - UI가 `Update`에서 매 프레임 상태를 읽음: 프로젝트 규칙 위반이다.
  - 자정 감지를 UI가 맡음: 창이 닫혀 있을 때 `RedDot` 갱신을 놓치고, 같은 판단이 UI 여러 곳에 흩어진다.
  - 수령 이벤트를 따로 둠(`OnClaimed`): 이벤트를 하나로 둔다는 아웃게임 규칙과 어긋난다. 연출은 수령 버튼을 누른 UI가 `Execute` 결과로 직접 재생하면 된다.
- **Consequences**
  - 매니저가 매 프레임 날짜를 비교하지만, 날짜 하나 비교라 비용은 무시할 만하다.
  - 자정이 지나면 이벤트만 오고 창을 새로 자동으로 열지는 않는다. 자동 열기는 `UI_AttendanceButton.Start` 한 번뿐이다.
  - `UI_AttendancePopup` 프리팹의 `ReadyBg`는 7칸 중 6칸에만 있다. 빠진 칸은 `null`을 허용하도록 처리하거나, 구현 전에 Unity Editor에서 프리팹을 보완해야 한다.

## 4. Out of Scope

- 서버 시각 검증 (기기 로컬 시각만 쓴다)
- 받지 못한 칸 몰아 받기
- 연속 출석 보너스
- 골드·젬 이외의 보상
- 하루 두 번 이상 수령

## 5. 용어 정의

| 용어 | 정의 | 코드 이름 |
| --- | --- | --- |
| 출석 | "보상 수령"을 눌러 그날의 보상을 받은 것. 접속만 하고 수령하지 않은 날은 출석이 아니다. | `AttendanceManager` |
| 칸 | 1~7일차 각각의 보상 자리. 출석할 때마다 다음 칸을 하나 채운다. | |
| 바퀴 | 1일차부터 7일차까지 한 번 도는 주기. 7일차를 받은 다음 출석에서 새 바퀴가 시작된다. | |
| 받은 칸 수 | 이번 바퀴에서 받은 칸의 개수(0~7). | `{이메일}_Attendance_ClaimedCount` |
| 마지막 수령 날짜 | 마지막으로 보상을 받은 로컬 날짜(`yyyy-MM-dd`). | `{이메일}_Attendance_LastClaimDate` |
| 하루 | 기기 로컬 시각 자정부터 다음 자정까지. 시·분은 보지 않고 날짜만 비교한다. | |
| 시계 | 현재 시각을 알려 주는 인터페이스. 테스트용 날짜 주입이나 서버 시각 교체를 위해 둔다. | `IClock`, `SystemClock` |
| 출석 상태 | 오늘 날짜 기준 판정 결과. 받을 수 있음 / 오늘 이미 받음 / 마지막 날짜가 미래라 막힘. | `AttendanceStatus` |
| 보상 테이블 | 7일치 보상(재화 종류와 양)을 담은 ScriptableObject. | `AttendanceRewardTable` |
| 재화 | 보상으로 주는 골드 또는 젬. | `CurrencyType.Gold`, `CurrencyType.Gem` |
| 출석 창 | 7칸과 수령 버튼이 있는 팝업. | `UI_AttendancePopup` |
| 레드닷 | 받을 보상이 있음을 알리는 HUD 표시. | `RedDot` |
