# ADR: 룰렛 구조 — 누를 때 확정·저장하고, 화면은 회전이 끝난 뒤 보여 준다

- 상태: 채택 (2026-12-09)
- 근거 문서: `Docs/features/roullet/spec-fixed.md` (이하 "스펙")
- 따르는 규칙: `CLAUDE.md`, `.claude/rules/outgame.md`, 출석 결정(`Docs/features/attendance/prd.md`의 ADR-1~7)
- 결정 방식: 기존 구조와 달라지는 다섯 가지를 기획자 인터뷰로 정했다(아래 "인터뷰로 정한 것").

> **스펙과 다른 점이 있다.** 이 ADR은 결과를 반영하는 시점을 스펙과 다르게 정했다. 스펙 문서는 고치지 않았고, 달라진 항목은 3장의 "스펙과 달라지는 항목"에 모았다. 스펙은 기획에서 따로 고친다.



## 1. 맥락 (Context)

### 해결하려는 문제

룰렛은 출석과 같은 "하루 N번" 아웃게임 기능이다. 그런데 출석에는 없던 **시간 차**가 하나 있다. 돌리기를 누른 뒤 휠이 약 3초 돌고 멈춘다. 구조를 정하려면 이 3초에 대해 세 가지를 정해야 한다.

1. 당첨 칸은 언제 정하나 (누를 때 / 멈출 때)
2. 횟수 차감과 젬 지급을 언제 **저장**하나 (누를 때 / 멈출 때)
3. 화면(HUD 젬, `RemainingText`, `RedDot`, 결과 문구)은 언제 **바뀌나** (누를 때 / 멈출 때)

스펙은 1을 "누를 때", 2와 3을 "멈출 때"로 정했다. 그리고 "회전 중 강제 종료하면 없던 일"로 했다. 이렇게 하려면 정한 결과를 3초 동안 어딘가 메모리에 들고 있어야 한다. 기존 아웃게임 구조에는 그런 자리가 없다. UI는 도메인 상태를 들지 않고, 매니저는 연출 시간을 모른다.

### 그 밖의 스펙 요구

| 스펙 요구 | 구조에 주는 제약 |
| --- | --- |
| 휠은 반드시 정해진 당첨 칸에 멈춘다. 화면의 칸과 반영되는 수량은 항상 같다. | 결과는 애니메이션보다 먼저 정해야 한다. 멈춘 각도로 결과를 읽으면 안 된다. |
| 벌칙 칸은 가진 젬보다 많이 잃지 않고 0에서 멈춘다. 문구는 실제로 잃은 양이다. | 반영 결과로 "실제로 바뀐 양"을 돌려줘야 한다. |
| 횟수와 마지막 날짜는 계정마다 따로 센다. 기록이 깨지면 오늘 3/3, 마지막 날짜가 미래면 0/3으로 막는다. | 출석과 같은 계정별 저장, 깨진 값 복구, 미래 날짜 차단이 필요하다. |
| 플레이 중 자정이 지나면 `RedDot`이 바로 켜지고, 열린 창은 3/3으로 바뀐다. | 출석과 같은 자정 감지가 필요하다. |
| 데이터는 ScriptableObject로 바꿀 수 있다. 데이터 오류는 돌리기를 막지 않고 경고만 남긴다. | 출석 테이블(`Validate`에서 예외)과 **반대** 정책이다. 보정 규칙이 필요하다. |

### 현재 시스템 상황

- 아웃게임은 `UI → UseCase → Manager → Domain ← Repository` 계층이다. Manager끼리는 서로 부르지 않고, 두 도메인에 걸친 일은 UseCase가 맡는다. UseCase의 `Execute`는 지금까지 `bool`만 돌려줬다.
- 출석이 같은 모양의 선례다.
  - 엔티티 `Attendance`가 오늘 날짜를 매개변수로 받아 판정한다. 엔티티는 시계를 모른다.
  - `IClock`/`SystemClock`이 `Outgame/Attendance` 폴더 안에 있다.
  - `PlayerPrefsAttendanceRepository`는 `{이메일}_` 접두 키를 쓰고, `Save` 안에서 `PlayerPrefs.Save()`를 바로 부른다.
  - `AttendanceManager.Update`가 날짜 변화를 감지해 이벤트를 일으킨다.
  - `ClaimAttendanceRewardUseCase`는 기록을 먼저, 재화 지급을 나중에 한다.
- 재화
  - `CurrencyManager.TryAddCurrency(type, amount)`는 음수를 받지 않는다.
  - `CurrencyManager.TrySpend(cost)`는 잔액이 모자라면 아무것도 하지 않고 `false`를 돌려준다. 스펙의 "0까지만 줄인다"와 다르다.
  - `Currency`는 음수를 만들 수 없다. 그래서 벌칙 칸의 음수 수량을 `Currency`로 담을 수 없다.
  - HUD의 `UI_Currency`는 `OnCurrencyChanged`가 오면 골드와 젬을 **즉시** 다시 그린다. 골드는 클릭마다 바뀐다.
- UI 에셋은 이미 GameScene에 놓여 있다. `UI_RouletteButton`(자식 `RedDot`), `UI_RoulettePopup`(`Wheel`, `Pin`, `GemIcon0~5`, `Amount0~5`, `SpinButton`, `CloseButton`, `RemainingText`, `MessageText`)이다. 이름을 그대로 쓰고 코드로 UI를 만들지 않는다.

### 제약 조건

- 기술
  - Unity 6000.3, .NET Standard 2.1(`DateOnly` 없음), uGUI와 TMP를 쓴다.
  - 저장은 PlayerPrefs다. 서버 시각 검증은 범위 밖이다.
- 규칙
  - 매니저는 UI를 모른다. UI는 `Update`에서 Refresh하지 않는다.
  - 매니저 이벤트는 하나(`OnXxxChanged`)다. 도메인 규칙은 4.Domain에 둔다.
  - 함수 분리는 1~2단계까지만 한다.
- 테스트: 횟수, 날짜, 뽑기, 데이터 보정 규칙은 EditMode 테스트로 확인할 수 있어야 한다. 그러려면 날짜와 난수를 밖에서 넣을 수 있어야 한다.
- 비용·보안: 무료 보상이고 값이 작다. 시계 조작은 출석과 같은 수준으로 허용한다. 조작을 막는 장치에 비용을 쓰지 않는다.



## 2. 고려한 대안 (Considered Options)

세 대안 모두 도메인 모델(엔티티, 테이블 SO, 저장소)은 같다. 다른 점은 위의 1~3을 언제 하느냐와, 그 사이 3초를 누가 맡느냐다.

### 대안 A: 누를 때 뽑고 바로 저장·지급한다. 화면 반영만 회전이 끝날 때까지 미룬다

- 흐름
  1. 돌리기를 누르면 `SpinRouletteUseCase.Execute()`가 칸을 뽑는다. 그다음 횟수를 차감해 저장하고 젬을 반영해 저장한다. 결과(칸 번호, 실제로 바뀐 양)를 값으로 돌려준다.
  2. 팝업은 그 칸에 멈추도록 약 3초 돌리는 **연출만** 한다.
  3. 다 돌면 결과 문구, HUD 젬, `RemainingText`, `RedDot`을 한 번에 보인다.
- 장점
  - 3초 동안 도메인 상태를 들 자리가 필요 없다. 저장이 끝난 뒤라 UI는 받은 결과 값을 보여 주기만 한다.
  - 출석 구조(UseCase에서 기록 먼저·지급 나중, 매니저 `Try...` → 저장 → 이벤트)를 그대로 쓴다.
  - 강제 종료해도 결과가 이미 저장돼 있다. 결과를 다시 뽑는 방법이 사라진다(스펙의 "알려진 제약" 하나가 없어진다).
  - 백그라운드나 씬 전환 중에도 반영이 사라지지 않는다.
- 단점
  - 스펙과 다르다. 저장 시점, 강제 종료 처리, 회전 중 자정 처리가 바뀐다(3장 참고).
  - 매니저 이벤트는 누를 때 오는데 화면은 멈춘 뒤 바뀌어야 한다. 그래서 "이벤트가 오면 바로 Refresh"라는 기존 UI 패턴에 **보류 장치**가 필요하다. HUD 젬과 `RedDot`이 여기에 해당한다.

### 대안 B: 누를 때 뽑아 팝업이 메모리에 들고 있다가, 멈추면 UseCase로 저장·지급한다 (스펙 그대로)

- 흐름: 팝업이 `RouletteManager.Draw()`로 칸 번호만 받는다(저장 없음). 3초 연출이 끝나면 `Execute(slotIndex)`로 횟수를 차감하고 젬을 반영한다.
- 장점
  - 스펙을 그대로 따른다.
  - 화면 반영이 저장과 같은 순간이라 UI 보류 장치가 필요 없다.
- 단점
  - UI가 "아직 반영되지 않은 결과"라는 도메인 상태를 3초 동안 든다. 회전 중 버튼 잠금과 자정 이벤트 무시를 빠뜨리면 반영이 어긋난다.
  - 강제 종료로 결과를 다시 뽑을 수 있다.
  - 팝업이 회전 중에 파괴되면 결과가 사라진다.

### 대안 C: 매니저가 회전 세션(결과, 시작 시각)을 들고, 시간이 다 되면 스스로 저장·지급한다

- 흐름: `RouletteManager.TryStartSpin()`이 결과와 시작 시각을 메모리에 든다. 매니저 `Update`에서 3초가 지나면 반영한다. 팝업은 매니저가 알려 준 결과에 맞춰 애니메이션만 한다.
- 장점
  - 팝업이 사라져도 회전이 끝까지 반영된다.
  - "회전 중" 상태가 한 곳(매니저)에만 있다.
- 단점
  - 반영에 재화가 끼므로 매니저가 `CurrencyManager`를 불러야 한다. "Manager끼리 참조하지 않는다"를 어긴다.
  - 연출 시간(3초)이 매니저로 들어간다. 매니저의 타이머와 UI 애니메이션의 끝이 어긋날 수 있다.
  - 회전 시작과 끝을 알리려면 이벤트가 하나 더 필요하다.



## 3. 결정 (Decision)

**대안 A(누를 때 확정·저장, 화면은 회전이 끝난 뒤 반영)**를 채택한다.

### 핵심 근거

1. **3초 동안 도메인 상태를 들 자리가 필요 없다.** 확정과 저장을 한 번에 끝내므로, 기존 계층에 "반영 대기 중인 결과"라는 새 개념을 넣지 않아도 된다. B는 그 상태를 UI에, C는 매니저에 두는데, 둘 다 기존 규칙과 부딪힌다.
2. **계층 규칙을 어기지 않는다.** 재화가 끼는 일은 UseCase가 맡고, 매니저는 자기 도메인만 다룬다. 매니저는 연출 시간을 모른다.
3. **출석과 같은 모양이다.** `ClaimAttendanceRewardUseCase`처럼 버튼 한 번에 UseCase 한 번이다. 다른 점은 "뽑기", "음수 수량", "화면 반영 보류" 셋이다.
4. **결과를 다시 뽑는 허점이 없어진다.** 스펙이 허용했던 강제 종료 재추첨이 구조상 불가능해진다.
5. 대가는 UI 보류 장치 두 개(HUD 젬, `RedDot`)다. 둘 다 UI 안에서 끝나므로 매니저와 도메인에는 영향이 없다.

### 인터뷰로 정한 것 (기존 패턴과 달라지는 부분)

| 질문 | 결정 | 기존 패턴과 다른 점 |
| --- | --- | --- |
| 당첨 결과를 언제 저장·지급하나 | **누를 때 저장·지급한다.** UI는 결과를 보여 주는 연출만 한다. | 스펙과 다르다(아래 표). |
| HUD 젬 표시를 어떻게 미루나 | **`UI_Currency`에 젬 표시 보류(`HoldGem`/`ReleaseGem`)를 추가한다.** 룰렛 팝업이 인스펙터로 참조해서 부른다. 골드는 계속 갱신한다. | UI가 다른 UI를 참조한다. 이벤트가 와도 바로 그리지 않는 경우가 생긴다. |
| `RemainingText`·`RedDot`은 언제 바뀌나 | **젬과 함께 멈춘 뒤에 바뀐다.** | `RedDot`도 같은 보류 장치가 필요하다. |
| `IClock`/`SystemClock` 위치 | **공용 폴더로 옮긴다.** 룰렛 작업 전에 따로 `refactor` 커밋으로 한다. | 출석 코드 경로가 바뀐다. |
| 벌칙의 "0까지만" | **UseCase가 `min(잔액, 벌칙)`을 구해 기존 `TrySpend`를 부른다.** `CurrencyManager`는 고치지 않는다. | 없음. |
| 반영 결과를 어떻게 넘기나 | **`Execute()`가 결과 값 객체 `RouletteSpinResult`를 돌려준다.** | UseCase가 `bool` 대신 값 객체를 돌려준다. |

### 스펙과 달라지는 항목

`spec-fixed.md`는 고치지 않았다. 아래 항목은 이 ADR이 우선하고, 기획에서 스펙을 맞춰 고친다.

| 스펙 위치 | 스펙 | 이 ADR |
| --- | --- | --- |
| 기능 요구사항, 룰렛 규칙 > 횟수 | 휠이 멈추는 순간 젬이 반영되고 횟수가 1 줄어든다. 누른 순간에는 줄지 않는다. | **누른 순간** 횟수를 차감하고 젬을 반영해 저장한다. **화면**에는 휠이 멈춘 뒤에 보인다. |
| 하루의 기준, 엣지 케이스 "회전 중 자정이 지남" | 멈춘 시점의 날짜로 처리한다. 어제의 3번째 회전이 자정 뒤에 멈추면 오늘 2/3이다. | **누른 시점**의 날짜로 처리한다. 어제 누른 3번째 회전은 어제 몫이다. 멈춘 뒤 화면은 오늘 3/3을 보인다. |
| 엣지 케이스 "회전 중 앱을 강제 종료" | 회전이 없던 일이 된다. 횟수와 젬이 그대로다. | **이미 반영돼 있다.** 다시 들어오면 횟수가 줄고 젬이 바뀐 상태다. 결과 문구는 보이지 않는다. |
| 엣지 케이스 "회전 중 앱을 백그라운드로 보냄" | 돌아오면 결과가 정상 반영된다. | 이미 반영돼 있다. 돌아오면 연출이 이어지고, 멈춘 뒤 화면이 바뀐다. |
| 알려진 제약 1 | 강제 종료로 결과를 다시 뽑을 수 있다(허용). | **없어진다.** |

화면 표 "상태별 표시"와 "흐름"(멈추는 순간 HUD 젬, `RemainingText`, `RedDot`이 함께 바뀜)은 사용자가 보는 결과가 같으므로 그대로 유지된다.

### 구성

도메인 폴더는 `Assets/01_Scripts/Outgame/Roulette`, UI 폴더는 `Assets/01_Scripts/UI/Roulette`다.

**공용 (선행 작업)**

- `IClock`, `SystemClock`을 `Outgame/Attendance`에서 `Assets/01_Scripts/Core/Time`으로 옮긴다. 출석 코드와 `SystemClockTests`는 경로만 바뀌고 동작은 같다. 에셋 이동은 Unity Editor에서 `.meta`와 함께 한다.

**4.Domain**

| 이름 | 종류 | 맡는 일 |
| --- | --- | --- |
| `RouletteSlot` | `[Serializable]` 기획 값 | `_currencyType`(젬), `_amount`(`double`, 0과 음수 허용), `_weight`(`double`)를 든다. 음수 수량이 있어서 `Currency`로 담지 않는다. |
| `RouletteTableSO` | ScriptableObject | `List<RouletteSlot>`을 든다. 에셋은 `Assets/07_Data/RouletteTable.asset`이다. 데이터 오류 보정과 뽑기 규칙을 맡는다. |
| `RouletteSpins` | 엔티티 (`IReadOnlyRouletteSpins`) | `_usedCount`(0~3)와 `_lastSpinDate`(`DateTime?`)를 든다. 출석의 `Attendance`와 같은 모양이다. |
| `RouletteStatus` | enum | `Spinnable`, `NoSpinsLeft`, `BlockedFutureDate`. |
| `RouletteSpinResult` | `readonly struct` 값 객체 | `IsSuccess`, `SlotIndex`, `AppliedAmount`(받은 양 +, 잃은 양 −, 꽝 0)를 든다. UI가 휠을 멈출 칸과 결과 문구를 정하는 데 쓴다. |
| `IRouletteRepository` | 저장소 인터페이스 | `Save(RouletteSpins)`, `Load()`. |
| `IRandomSource` | 인터페이스 | `double NextDouble()`(0 이상 1 미만). 뽑기 결과를 테스트에서 고정하려고 둔다. |

- `RouletteSpins`
  - `GetRemaining(DateTime today)`: 마지막 날짜가 오늘이면 `3 - _usedCount`, 과거이거나 없으면 3, 미래면 0이다.
  - `GetStatus(DateTime today)`: 위 값으로 판정한다. 마지막 날짜가 미래면 `BlockedFutureDate`다.
  - `TryConsume(DateTime today)`
    - 돌릴 수 있으면, 날짜가 바뀐 경우 `_usedCount`를 0으로 돌린 뒤 1 올리고 `_lastSpinDate`를 오늘로 바꾼다.
    - 돌릴 수 없으면 아무것도 바꾸지 않고 `false`를 돌려준다.
  - 하루 3회는 엔티티의 상수다(출석의 `DayCount`와 같은 방식). 스펙이 데이터로 빼라고 한 것은 칸 정보뿐이다.
- `RouletteTableSO`
  - `GetSlots()`: 항상 6칸을 돌려준다.
    - 항목이 6개보다 많으면 앞 6개만 쓴다.
    - 모자란 칸은 빈 칸(수량 표시 없음, 가중치 0)으로 채운다.
    - 음수 가중치는 0으로 본다.
  - `Pick(double roll)`: 보정한 가중치의 누적합에서 `roll`이 떨어진 칸 번호를 돌려준다.
    - 가중치 합이 0이면 빈 칸이 아닌 칸끼리 같은 확률로 고른다(후속 조치 참고).
    - 항목이 하나도 없으면 `-1`이다.
  - `LogWarnings()`: 스펙의 "데이터 오류" 표에 해당하면 경고를 남긴다. 예외는 던지지 않는다. 수량이 0이나 음수인 칸은 경고하지 않는다.
  - 테이블 자체가 연결되지 않은 것은 데이터 오류가 아니라 씬 설정 오류다. 출석처럼 매니저 `Awake`에서 예외를 던진다.

**5.Repository**

- `PlayerPrefsRouletteRepository(string email)`
  - 키
    - `{이메일}_Roulette_UsedCount`: int
    - `{이메일}_Roulette_LastSpinDate`: `yyyy-MM-dd`, `CultureInfo.InvariantCulture`
  - 키가 없거나 값이 깨졌으면 경고를 남기고 0회, 날짜 없음(오늘 3/3)으로 돌려준다. 깨진 경우는 횟수가 범위 밖, 날짜를 읽을 수 없음, 횟수와 날짜 유무가 맞지 않음이다.
  - `Save` 안에서 `PlayerPrefs.Save()`를 바로 부른다. 출석 ADR-4와 같은 이유다. 누른 직후 강제 종료해도 같은 회전을 다시 받지 못하게 한다.
- `UnityRandomSource : IRandomSource`: `UnityEngine.Random.value`를 1 미만으로 맞춰 돌려준다.

**3.Manager**

- `RouletteManager : SingletonBehaviour<RouletteManager>`
  - `Awake`는 다음 순서로 준비한다.
    1. 테이블이 연결됐는지 확인하고 `LogWarnings()`를 부른다.
    2. `SystemClock`과 `UnityRandomSource`를 만든다.
    3. 로그인을 확인한다. 로그인하지 않았으면 LoginScene을 연다.
    4. 저장소를 만들고 `Load()`한다.
  - `Update`: 출석과 같이 `_clock.Now.Date`를 마지막으로 본 날짜와 비교한다. 바뀌었으면 `OnRouletteChanged`를 일으킨다. 저장은 하지 않는다.
  - 읽기: `Get()`, `GetStatus()`, `GetRemaining()`, `GetSlots()`.
  - `Draw()`: `_table.Pick(_random.NextDouble())`를 돌려준다. 상태를 바꾸지 않고, 저장도 이벤트도 없다.
  - `TryConsume()`: 지금 시계로 `TryConsume`한다. 성공하면 저장하고 `OnRouletteChanged`를 일으킨다. 실패하면 저장도 알림도 하지 않는다.
  - 이벤트는 `event Action<IReadOnlyRouletteSpins> OnRouletteChanged` 하나다.

**2.UseCase**

- `SpinRouletteUseCase`: `MonoBehaviour`가 아닌 일반 클래스이고 상태를 들지 않는다.
  - `CanExecute()`: 상태가 `Spinnable`이고, 칸이 하나 이상 있다.
  - `Execute()`: 돌리기를 누를 때 한 번 부르고 `RouletteSpinResult`를 돌려준다. 실패하면 아무것도 바꾸지 않고 `IsSuccess == false`를 돌려준다.
    1. `CanExecute()`를 다시 확인한다.
    2. `RouletteManager.Draw()`로 칸을 뽑는다.
    3. `RouletteManager.TryConsume()`으로 횟수를 **먼저** 차감하고 저장한다. 누른 순간의 날짜로 판정한다.
    4. 칸 수량에 따라 젬을 바꾼다.
       - 양수: `CurrencyManager.TryAddCurrency(Gem, amount)`
       - 0: 아무것도 하지 않는다.
       - 음수: `min(잔액, |amount|)`만큼 `TrySpend`한다. 잔액이 0이면 부르지 않는다.
    5. 칸 번호와 실제로 바뀐 양을 담아 돌려준다.
  - 순서는 출석 ADR-5와 같다(기록 먼저, 지급 나중). 4단계가 실패하는 일은 정상적으로 없지만, 실패하면 오류 로그를 남긴다.

**1.Presentation**

- `UI_Currency`(기존, 수정)
  - `HoldGem()`: 젬 글자를 지금 값으로 고정한다. 보류 중에도 `Refresh`는 골드를 계속 그린다.
  - `ReleaseGem()`: 보류를 풀고 `Refresh()`를 한 번 부른다.
- `UI_RouletteButton`(HUD)
  - 누르면 창을 연다. 자동으로 창을 열지 않는다.
  - `OnRouletteChanged`가 오면 `GetRemaining() > 0`일 때만 `RedDot`을 켠다.
  - `HoldRedDot()`/`ReleaseRedDot()`: `UI_Currency`와 같은 방식의 보류 장치다.
- `UI_RoulettePopup`
  - 인스펙터로 `UI_Currency`와 `UI_RouletteButton`을 참조한다.
  - 열 때(`OnEnable`)
    - 휠을 기본 위치로 되돌린다.
    - `GetSlots()`로 `Amount0~5`를 채운다. 빈 칸은 빈 문자열, 음수는 "-5"처럼 쓴다.
    - 상태에 맞는 문구를 그린다.
  - 돌리기를 누르면 아래 순서로 처리한다. **순서가 중요하다.** `Execute`가 이벤트를 같은 프레임에 바로 일으키므로, 보류를 먼저 걸어야 화면이 미리 바뀌지 않는다.
    1. `CanExecute()`를 확인한다.
    2. 문구를 지우고 `SpinButton`·`CloseButton`을 막는다. 회전 중 표시를 켠다(`_isSpinning`).
    3. `HoldGem()`, `HoldRedDot()`을 부른다.
    4. `Execute()`를 부른다. 실패하면 보류를 풀고 버튼을 되돌린다.
    5. 코루틴으로 약 3초 돌린다. 한 바퀴 이상 돌다가 `SlotIndex` 칸이 `Pin` 아래에 오도록 감속한다.
    6. `ReleaseGem()`, `ReleaseRedDot()`을 부르고, 회전 중 표시를 끈다. `RemainingText`와 버튼을 다시 그리고, `AppliedAmount`로 결과 문구를 띄운다.
  - 회전 중에 `OnRouletteChanged`가 와도 `RemainingText`와 버튼을 그리지 않는다. 누를 때 온 이벤트와 자정 이벤트 모두 그렇다. 멈춘 뒤 6단계에서 한 번 그린다.
  - `OnDisable`에서 회전 중이었다면 보류를 푼다. 회전 중에는 닫을 수 없지만, 씬 전환 같은 예외에서 HUD가 멈춘 채로 남지 않게 한다.
  - 휠은 `Time.unscaledDeltaTime`으로 돌린다. 다른 기능이 `timeScale`을 바꿔도 약 3초가 지켜진다.
  - 결과 문구는 다음에 돌리거나 창을 다시 열 때까지 남는다. 마지막 회전 직후에는 결과 문구를, 창을 다시 열면 "내일 다시 돌릴 수 있어요"를 보인다.

### 데이터 흐름 요약

```
[SpinButton] → UI_RoulettePopup
   ├─ SpinRouletteUseCase.CanExecute()
   ├─ UI_Currency.HoldGem(), UI_RouletteButton.HoldRedDot()          (화면 고정)
   ├─ SpinRouletteUseCase.Execute() → RouletteSpinResult             (여기서 확정·저장 끝)
   │     ├─ RouletteManager.Draw()        → RouletteTableSO.Pick(random)
   │     ├─ RouletteManager.TryConsume()  → Save → OnRouletteChanged (팝업·RedDot은 보류 중)
   │     └─ CurrencyManager.TryAddCurrency / TrySpend → OnCurrencyChanged (골드만 갱신, 젬은 보류 중)
   ├─ (코루틴 약 3초, SlotIndex 칸에 멈춤)                            (연출만)
   └─ ReleaseGem(), ReleaseRedDot(), RemainingText·버튼·결과 문구 갱신  (화면 반영)
```



## 4. 결과 및 트레이드오프 (Consequences)

### 긍정적 영향

- **반영 대기 상태가 없다.** 누르는 순간 저장까지 끝나므로 강제 종료, 백그라운드, 씬 전환, 팝업 파괴 중 어느 경우에도 결과가 사라지거나 두 번 반영되지 않는다.
- **강제 종료로 결과를 다시 뽑을 수 없다.** 스펙이 허용했던 허점이 구조상 없어진다.
- 횟수, 날짜, 뽑기, 데이터 보정 규칙이 모두 4.Domain에 있다. 날짜는 매개변수로, 난수는 `double roll`로 받으므로 EditMode 테스트가 단순하다.
- 출석과 같은 모양이라 리뷰와 구현이 빠르다. 저장 키, 깨진 값 복구, 미래 날짜 차단, 자정 감지, 기록 먼저·지급 나중을 같은 방식으로 쓴다.
- 연출(회전 시간, 감속 곡선)은 UI 안에만 있다. 아웃게임 코드를 건드리지 않고 바꿀 수 있다.
- `CurrencyManager`를 고치지 않는다. `IClock`을 공용으로 옮기면 출석과 룰렛 모두 도메인 폴더 경계가 지켜진다.

### 부정적 영향 / 리스크

- **저장된 값과 화면이 3초 동안 다르다.** 보류 중에는 HUD 젬과 `RedDot`이 이전 값을 보인다. 이 동안 다른 기능이 같은 값을 화면에 그리면 어긋난다.
  - 예: 룰렛 회전 중 출석 창에서 젬을 받으면 HUD 젬이 회전이 끝날 때까지 오르지 않는다. 스펙의 "출석 창과 룰렛 창은 서로 영향 없이 따로 동작한다"와 표시가 잠깐 다르다. 값은 맞고, 회전이 끝나면 바로 맞춰진다.
  - 앞으로 젬을 쓰는 화면(예: 젬 상점)이 생기면 회전 중에 보류된 값과 실제 잔액이 다를 수 있다.
- **"이벤트가 오면 바로 그린다"는 UI 패턴에 예외가 생긴다.** `UI_Currency`와 `UI_RouletteButton`에 보류 상태가 들어가고, 팝업이 이 둘을 직접 참조한다(UI → UI). 비슷한 연출이 늘어나면 보류 장치가 여기저기 흩어질 수 있다.
- **호출 순서에 의존한다.** 보류를 `Execute`보다 먼저 걸지 않거나, 실패와 예외 경로에서 풀지 않으면 화면이 미리 바뀌거나 멈춘 채로 남는다. 이 부분은 EditMode 테스트로 잡기 어려워 Play 모드 확인에 의존한다.
- **스펙 문서와 구현이 잠시 어긋난다.** 스펙이 고쳐지기 전까지는 리뷰나 테스트를 스펙 기준으로 하면 "누를 때 저장"이 버그로 보일 수 있다.
- **기록과 지급 사이 강제 종료**: 횟수는 바로 디스크에 쓰지만 젬 저장은 Unity 종료 시점에 맡긴다. 그 사이에 꺼지면 보상이나 벌칙이 빠질 수 있다. 출석과 같은 수준이고, 두 번 받는 것보다 덜 나쁜 쪽이다.
- **강제 종료 뒤 결과 문구를 볼 수 없다.** 다시 들어오면 젬과 횟수는 바뀌어 있지만, 무엇이 당첨됐는지는 알려 주지 않는다.
- **데이터 오류 정책이 출석과 반대다.** 출석 테이블은 잘못되면 예외를 던지고, 룰렛 테이블은 경고 후 보정한다. 기획자가 두 테이블을 같은 감각으로 다루면 경고를 놓칠 수 있다.

### 후속 조치

- **구현 전**
  - 기획: `spec-fixed.md`를 3장의 "스펙과 달라지는 항목"에 맞춰 고친다. 스펙이 고쳐질 때까지 이 ADR이 우선한다.
  - 기획 확인: 항목이 6개보다 적고 가중치 합이 0이면 "6칸 모두 같은 확률"과 "빈 칸은 당첨되지 않는다"가 부딪힌다. 이 ADR은 **빈 칸을 뺀 칸끼리 같은 확률**로 정했다.
  - `refactor` 커밋: `IClock`/`SystemClock`을 `Assets/01_Scripts/Core/Time`으로 옮긴다. 출석 테스트가 그대로 통과하는지 확인한다.
  - `Assets/07_Data/RouletteTable.asset`을 스펙의 표대로 만든다. 수량은 1·2·3·5·10·30젬, 확률은 35·25·20·12·6·2다.
- **구현 순서**: Domain → Repository → Manager → UseCase → UI(`UI_Currency` 보류 → `UI_RouletteButton` → `UI_RoulettePopup`) 순서로 쌓는다. 출석처럼 이슈를 나눠 진행한다.
- **테스트 기준 (EditMode)**
  - `RouletteSpins`: 3회 소진, 다음 날 3/3, 미래 날짜 0/3, 생성자 불변식.
  - `RouletteTableSO`
    - 항목이 6개 초과·미만인 경우, 음수 가중치, 가중치 합 0, 빈 목록의 `Pick`.
    - 경계값 `roll`(0, 0.999…)이 맞는 칸으로 떨어지는지.
  - 저장소: 키 없음, 깨진 값, 이메일별 분리.
  - `RouletteSpinResult`, `SpinRouletteUseCase`: 벌칙 칸에서 잔액이 모자랄 때 0까지만 줄고 `AppliedAmount`가 실제로 잃은 양인지. 실패하면 아무것도 바뀌지 않는지.
- **수동 확인 (Play 모드)**
  - 회전 중 HUD 젬과 `RedDot`이 고정되고, 골드는 계속 오른다.
  - 멈추는 순간 젬, `RemainingText`, `RedDot`, 결과 문구가 함께 바뀐다.
  - 회전 중 자정이 지나면(시계를 주입해 재현), 멈춘 뒤 3/3이 보인다.
  - 회전 중 강제 종료하고 다시 들어오면 횟수와 젬이 반영돼 있다.
  - 출석 창과 함께 열어도 문제가 없다. 창을 다시 열면 휠이 기본 위치에 있다.
- **다시 볼 시점**
  - 회전 중에 젬 값을 읽는 화면이 하나 더 생기면, UI별 보류 장치 대신 "표시용 재화 값"을 한 곳에서 관리할지 다시 정한다.
  - 보상이 젬 외의 재화로 넓어지거나, 유료·광고로 횟수를 늘리거나, 서버 시각 검증을 넣을 때 이 결정을 다시 검토한다.
  - 같은 "하루 N번" 기능이 하나 더 생기면 `Attendance`와 `RouletteSpins`의 날짜 판정을 공통으로 뺄지 검토한다. 지금은 두 곳뿐이라 빼지 않는다.
