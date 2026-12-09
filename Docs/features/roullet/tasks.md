# 룰렛 태스크 목록

[ADR](adr.md)의 구조 결정을 따른다. 규칙, 수치, 화면의 기준은 [확정 스펙](spec-fixed.md)이다. 스펙과 ADR이 다른 항목(저장 시점, 회전 중 자정, 강제 종료)은 ADR 3장 "스펙과 달라지는 항목"을 따른다.

## 원칙

- 태스크 하나가 Play에서 눈으로 확인할 수 있는 동작 하나를 끝까지 완성한다. 기획 에셋, 도메인, 저장소, 매니저, 유스케이스, UI 가운데 그 동작이 지나가는 부분을 함께 만든다.
- 앞 태스크의 결과 위에 순서대로 쌓는다.
- 규칙(횟수, 날짜, 뽑기, 데이터 보정, 저장소)은 `Assets/01_Scripts/Tests/Editor/Roulette`의 EditMode 테스트로 확인한다. 씬 연결, 회전 연출, 화면 보류, 앱 생명주기는 Play로 확인한다.
- 날짜 경계는 EditMode에서 날짜를 매개변수로 넘겨 확인한다. 뽑기는 `roll` 값을 직접 넘겨 확인한다. Play에서는 기기 시계와 PlayerPrefs 값을 바꿔 재현한다.

## 모든 태스크의 공통 완료 조건

- Unity Console에 컴파일 오류가 없다.
- `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 통과한다.
- 기존 EditMode 테스트(출석, 재화, 피버 등)를 포함해 모든 EditMode 테스트가 통과한다.
- 화면을 바꿨으면 1080×2400 세로 화면에서 확인한다. 한글 문구는 `ONE-Mobile-POP SDF`로 보인다.
- 코드와 씬 작업은 `CLAUDE.md`와 `.claude/rules/outgame.md`를 따른다. 프리팹의 기존 자식 이름을 그대로 쓴다.

## 순서 한눈에 보기

| # | 제목 | 이 태스크만 끝내도 화면에서 보여 줄 수 있는 동작 | 쓰는 앞 태스크 |
| --- | --- | --- | --- |
| 1 | 룰렛 창을 열어 휠과 남은 횟수 보기 | HUD 룰렛 버튼에 `RedDot`이 켜져 있고, 누르면 데이터의 수량이 적힌 휠과 "남은 횟수: 3/3"이 보인다. 저장된 기록에 따라 0/3과 안내 문구도 보인다. | — |
| 2 | 돌려서 젬 받기 | 돌리기를 누르면 휠이 약 3초 돌아 당첨 칸에 멈추고, 그 순간 HUD 젬, 남은 횟수, `RedDot`, 결과 문구가 함께 바뀐다. 3번 돌리면 막힌다. | 1의 테이블, 엔티티, 저장소, 매니저, 창 |
| 3 | 꽝·벌칙 칸과 자정 갱신 | 꽝 칸은 젬이 그대로이고, 벌칙 칸은 젬을 0까지만 잃는다. 플레이 중 자정이 지나면 `RedDot`과 열린 창이 바로 3/3으로 돌아온다. | 2의 유스케이스, 회전 흐름, 화면 보류 |

## 태스크 1. 룰렛 창을 열어 휠과 남은 횟수 보기

### 설명

룰렛의 "읽기" 경로를 끝까지 연결한다. 돌리기는 아직 하지 않는다. 이 태스크가 끝나면 기획 데이터와 저장된 기록이 휠, `RemainingText`, `SpinButton`, `MessageText`, HUD `RedDot`에 그대로 드러난다.

- **선행 작업 (별도 `refactor` 커밋)**: `IClock`과 `SystemClock`을 `Outgame/Attendance`에서 `Assets/01_Scripts/Core/Time`으로 옮긴다. 에셋 이동은 Unity Editor에서 `.meta`와 함께 한다. 출석 동작과 테스트는 그대로여야 한다.
- **4.Domain**
  - `RouletteSlot`: 재화 종류, 수량(`double`, 0·음수 허용), 가중치(`double`)를 든다.
  - `RouletteTableSO`
    - `GetSlots()`는 항상 6칸을 돌려준다. 항목이 6개보다 많으면 앞 6개만 쓰고, 모자라면 빈 칸을 채운다.
    - `LogWarnings()`는 스펙 "데이터 오류" 표의 상황에 경고를 남긴다. 수량이 0이나 음수인 칸은 경고하지 않는다.
  - `RouletteSpins`(`IReadOnlyRouletteSpins`): 생성자 불변식, `GetRemaining(today)`, `GetStatus(today)`.
  - `RouletteStatus`, `IRouletteRepository`.
- **5.Repository**: `PlayerPrefsRouletteRepository(email)`의 `Load`/`Save`. 키 구조, 깨진 값 복구, `Save` 안의 `PlayerPrefs.Save()`는 ADR대로 한다. 이 태스크에서 `Save`를 부르는 곳은 아직 없지만 테스트로 확인한다.
- **3.Manager**: `RouletteManager`
  - `Awake`: 테이블 연결 확인, 경고, 시계 생성, 로그인 확인, 저장소 생성과 불러오기.
  - 읽기: `Get()`, `GetStatus()`, `GetRemaining()`, `GetSlots()`.
  - 이벤트: `OnRouletteChanged`를 선언한다.
- **1.Presentation**
  - `UI_RouletteButton`: 버튼을 누르면 창을 연다. `RedDot`은 남은 횟수가 1 이상일 때만 켠다. 창을 자동으로 열지 않는다.
  - `UI_RoulettePopup`
    - 열 때 휠을 기본 각도로 두고, `Amount0~5`를 데이터 수량으로 채운다. 빈 칸은 비우고, 음수는 "-5", 0은 "0"으로 쓴다.
    - `RemainingText`를 "남은 횟수: N/3"으로 그린다. 남은 횟수가 0이면 `SpinButton`을 막고 "내일 다시 돌릴 수 있어요"를 띄운다.
    - `CloseButton`으로만 닫는다.
- **에셋과 씬**
  - `Assets/07_Data/RouletteTable.asset`을 만든다. 1·2·3·5·10·30젬, 가중치 35·25·20·12·6·2다.
  - GameScene의 Manager 묶음에 `RouletteManager`를 두고 테이블을 연결한다. 이미 배치된 `UI_RouletteButton`과 `UI_RoulettePopup`에 스크립트와 참조를 연결한다.

### 완료 조건 (EditMode 테스트)

- `RouletteSpins`
  - Given 기록이 없는(0회, 날짜 없음) 상태, When 오늘 날짜로 남은 횟수와 상태를 구한다, Then 3이고 `Spinnable`이다.
  - Given 오늘 3회를 쓴 상태, When 오늘 날짜로 구한다, Then 0이고 `NoSpinsLeft`다.
  - Given 어제 3회를 쓴 상태, When 오늘 날짜로 구한다, Then 3이고 `Spinnable`이다. 쓰지 않은 횟수는 넘어가지 않는다.
  - Given 마지막 날짜가 내일인 상태, When 오늘 날짜로 구한다, Then 0이고 `BlockedFutureDate`다.
  - Given 사용 횟수가 범위 밖이거나, 0회인데 날짜가 있거나, 1회 이상인데 날짜가 없는 값, When 엔티티를 만든다, Then 예외가 난다.
- `RouletteTableSO`
  - Given 8개 항목, When `GetSlots()`를 부른다, Then 앞 6개만 순서대로 돌려준다.
  - Given 4개 항목, When `GetSlots()`를 부른다, Then 6칸을 돌려주고 4·5번은 빈 칸이다.
  - Given 항목이 없음, When `GetSlots()`를 부른다, Then 6칸 모두 빈 칸이다.
  - Given 수량이 0이나 음수이고 가중치가 정상인 항목, When `LogWarnings()`를 부른다, Then 경고가 남지 않는다.
- `PlayerPrefsRouletteRepository`
  - Given 키가 없는 이메일, When `Load()`한다, Then 0회, 날짜 없음이다.
  - Given 저장한 기록, When 같은 이메일로 `Load()`한다, Then 같은 횟수와 날짜다. 다른 이메일로 `Load()`하면 0회, 날짜 없음이다.
  - Given 횟수가 범위 밖, 날짜를 읽을 수 없음, 횟수와 날짜 유무가 맞지 않는 저장 값, When `Load()`한다, Then 경고를 남기고 0회, 날짜 없음이다.

### 완료 조건 (Play로 확인)

- Given 처음 로그인한 계정, When GameScene에 들어간다, Then 룰렛 창은 자동으로 열리지 않고 HUD 룰렛 버튼의 `RedDot`이 켜져 있다.
- Given GameScene에 들어온 상태, When 룰렛 버튼을 누른다, Then 창이 열린다. 휠의 `Amount0~5`가 1, 2, 3, 5, 10, 30이고, `RemainingText`는 "남은 횟수: 3/3", `SpinButton`은 누를 수 있고, `MessageText`는 비어 있다.
- Given 창을 열어 본 상태, When `CloseButton`을 누른다, Then 창이 닫히고 `RedDot`은 계속 켜져 있다. 창 바깥을 눌러서는 닫히지 않는다.
- Given `RouletteTable.asset`의 3번 수량을 -5, 4번 수량을 0으로 바꾸고 항목을 4개로 줄인 상태, When 창을 연다, Then `Amount3`은 "-5"다. `Amount4`·`Amount5`는 비어 있다. Console에는 "항목이 6개보다 적음" 경고만 남는다(수량 0·음수에 대한 경고는 없다). 확인한 뒤 에셋을 원래 값으로 되돌린다.
- Given PlayerPrefs에 그 계정의 오늘 사용 횟수를 3으로 넣은 상태, When GameScene에 들어가 창을 연다, Then `RedDot`은 꺼져 있다. `RemainingText`는 "남은 횟수: 0/3", `SpinButton`은 회색으로 막혀 있고, `MessageText`는 "내일 다시 돌릴 수 있어요"다.
- Given 마지막 날짜를 내일로 넣은 상태, When 창을 연다, Then 위와 같이 0/3으로 막히고 `RedDot`도 꺼져 있다.
- Given 날짜 값을 깨진 문자열로 넣은 상태, When GameScene에 들어간다, Then Console에 경고가 남고 창은 3/3으로 열린다.
- Given 계정 A의 기록을 0/3으로 만든 상태, When 계정 B로 로그인한다, Then B는 3/3이고 `RedDot`이 켜져 있다.
- Given `RouletteManager`에 테이블을 연결하지 않은 상태, When Play를 누른다, Then `Awake`에서 연결 누락 예외가 Console에 남는다. 확인한 뒤 다시 연결한다.
- 출석 창과 출석 테스트는 `IClock` 이동 전과 같이 동작한다.

## 태스크 2. 돌려서 젬 받기

### 설명

ADR의 핵심 흐름을 연결한다. **누를 때 확정·저장하고, 화면은 회전이 끝난 뒤 바뀐다.** 이 태스크에서는 기본 데이터(모두 양수)로 젬을 받는 경로를 끝까지 만든다. 꽝·벌칙 칸의 반영은 태스크 3에서 한다.

- **4.Domain**
  - `RouletteTableSO.Pick(roll)`: 보정한 가중치의 누적합에서 칸을 고른다. 음수 가중치는 0으로 본다. 빈 칸은 뽑히지 않는다. 가중치 합이 0이면 빈 칸을 뺀 칸끼리 같은 확률로 고른다(ADR). 항목이 없으면 `-1`이다.
  - `RouletteSpins.TryConsume(today)`: 날짜가 바뀌었으면 사용 횟수를 0으로 돌린 뒤 1 올리고, 마지막 날짜를 오늘로 바꾼다. 돌릴 수 없으면 아무것도 바꾸지 않는다.
  - `IRandomSource`, `RouletteSpinResult`(`IsSuccess`, `SlotIndex`, `AppliedAmount`).
- **5.Repository**: `UnityRandomSource`.
- **3.Manager**: `Draw()`, `TryConsume()`. `TryConsume`은 성공하면 저장하고 `OnRouletteChanged`를 일으킨다.
- **2.UseCase**: `SpinRouletteUseCase`
  - `CanExecute()`: 상태가 `Spinnable`이고 칸이 하나 이상이다.
  - `Execute()`: 뽑기 → 횟수 차감·저장 → 양수 수량이면 `TryAddCurrency(Gem, amount)` → 결과 반환. 0·음수 칸은 이 태스크에서 반영하지 않고, 결과만 돌려준다(태스크 3에서 완성).
- **1.Presentation**
  - `UI_Currency`: `HoldGem()`/`ReleaseGem()`. 보류 중에도 골드는 계속 갱신한다.
  - `UI_RouletteButton`: `HoldRedDot()`/`ReleaseRedDot()`. `OnRouletteChanged`를 구독해 `RedDot`을 다시 그린다.
  - `UI_RoulettePopup`: ADR의 돌리기 순서 1~6을 따른다. **보류를 `Execute`보다 먼저 건다.**
    - 회전은 `Time.unscaledDeltaTime`으로 약 3초 돈다. 한 바퀴 이상 돌다가 서서히 느려지며 `SlotIndex` 칸이 `Pin` 아래에 오도록 멈춘다.
    - 회전 중에는 `SpinButton`과 `CloseButton`을 막고, `OnRouletteChanged`가 와도 `RemainingText`를 그리지 않는다.
    - 멈추면 보류를 풀고 "젬 N개 획득!"을 띄운다. `OnDisable`에서 회전 중이었다면 보류를 푼다.
    - 마지막 회전 직후에는 결과 문구를 먼저 보인다. 창을 다시 열면 "내일 다시 돌릴 수 있어요"를 보인다.

### 완료 조건 (EditMode 테스트)

- `RouletteTableSO.Pick`
  - Given 기본 데이터(가중치 35·25·20·12·6·2), When `roll`이 0, 0.3499, 0.35, 0.98, 0.9999다, Then 각각 0, 0, 1, 5, 5번 칸이다.
  - Given 2번 칸 가중치가 음수, When 2번 칸 구간에 해당하던 `roll`을 넣는다, Then 2번 칸은 나오지 않는다. 음수 가중치를 0으로 보고 다시 나눈 구간대로 뽑힌다.
  - Given 4개 항목과 빈 칸 2개, When `roll`을 0부터 1 미만까지 고르게 넣는다, Then 4·5번 칸은 한 번도 나오지 않는다.
  - Given 6개 항목의 가중치 합이 0, When `roll` 0, 0.5, 0.99를 넣는다, Then 각각 0, 3, 5번 칸이다(6칸 같은 확률).
  - Given 3개 항목의 가중치 합이 0, When `roll`을 넣는다, Then 0~2번 칸만 같은 확률로 나온다.
  - Given 항목이 없음, When `Pick`한다, Then `-1`이다.
- `RouletteSpins.TryConsume`
  - Given 오늘 0회, When 오늘 날짜로 세 번 `TryConsume`한다, Then 모두 `true`이고 남은 횟수가 2, 1, 0이 된다.
  - Given 오늘 3회, When `TryConsume`한다, Then `false`이고 횟수와 날짜가 그대로다.
  - Given 어제 3회, When 오늘 날짜로 `TryConsume`한다, Then `true`이고 오늘 남은 횟수는 2다.
  - Given 마지막 날짜가 미래, When `TryConsume`한다, Then `false`이고 아무것도 바뀌지 않는다.

### 완료 조건 (Play로 확인)

- Given 3/3이고 젬이 G개인 상태, When `SpinButton`을 누른다, Then 다음이 모두 맞다.
  - 직전 결과 문구가 지워진다.
  - 휠이 한 바퀴 이상 빠르게 돌다가 느려져 약 3초 뒤 멈춘다.
  - 회전 중에는 `SpinButton`과 `CloseButton`을 누를 수 없다.
  - 회전 중에는 HUD 젬이 G 그대로이고, `RemainingText`는 "3/3" 그대로다.
- Given 위 회전 중, When 카피바라를 누른다, Then HUD 골드는 바로 오른다.
- Given 휠이 멈춘 순간, When 화면을 본다, Then `Pin` 아래 칸의 수량 N만큼 HUD 젬이 G+N이 되고, `RemainingText`는 "남은 횟수: 2/3", `MessageText`는 "젬 N개 획득!"이다. 이 세 가지가 함께 바뀐다.
- Given 2/3, When 두 번 더 돌린다, Then 마지막 회전이 멈추는 순간 `RedDot`이 꺼진다. `RemainingText`는 "0/3", `SpinButton`은 막히고, `MessageText`는 결과 문구다.
- Given 0/3에서 창을 닫은 상태, When 창을 다시 연다, Then 휠은 기본 각도이고 `MessageText`는 "내일 다시 돌릴 수 있어요"다.
- Given 10번 이상 돌려 본 상태(PlayerPrefs로 횟수를 되돌려 가며), When 멈춘 칸과 받은 젬을 비교한다, Then 매번 같다.
- Given 회전 중, When 앱을 강제 종료하고 다시 로그인해 창을 연다, Then 횟수가 이미 1 줄어 있고 HUD 젬도 당첨 수량만큼 바뀌어 있다(ADR: 누를 때 저장).
- Given 회전 중, When 앱을 백그라운드로 보냈다가 돌아온다, Then 회전이 이어지거나 멈춘 상태이고, 멈춘 뒤 젬, 횟수, 문구가 정상으로 보인다.
- Given 빈 데이터(항목 0개)로 바꾼 상태, When 돌리기를 누른다, Then 아무 일도 일어나지 않고 횟수와 젬이 그대로다. 확인한 뒤 에셋을 되돌린다.

## 태스크 3. 꽝·벌칙 칸과 자정 갱신

### 설명

수량이 0이거나 음수인 칸의 반영과, 플레이 중 날짜가 바뀌는 경우를 완성한다.

- **2.UseCase**: `SpinRouletteUseCase.Execute()`의 4단계를 완성한다.
  - 0: 젬을 바꾸지 않고 `AppliedAmount`는 0이다.
  - 음수: `min(잔액, |수량|)`만큼 `TrySpend`하고, 실제로 잃은 양을 음수로 `AppliedAmount`에 담는다. 잔액이 0이면 `TrySpend`를 부르지 않는다.
  - 지급이 실패하면 오류 로그를 남긴다.
  - 잃는 양 계산을 EditMode로 확인하기 어렵다면(유스케이스가 싱글톤 매니저를 부름), 계산식만 4.Domain의 작은 함수로 둔다. 이 경우 유스케이스는 그 함수를 부르기만 한다.
- **3.Manager**: `RouletteManager.Update`에서 `_clock.Now.Date`를 마지막으로 본 날짜와 비교한다. 바뀌었으면 `OnRouletteChanged`를 일으킨다. 마지막으로 본 날짜는 `Awake`에서 채우고, 로그인 전에는 아무것도 하지 않는다.
- **1.Presentation**
  - `UI_RoulettePopup`
    - 결과 문구: 0이면 "꽝! 다음 기회에", 음수면 "젬 N개를 잃었어요"(N은 실제로 잃은 양)를 띄운다.
    - 회전 중이 아닐 때 자정 이벤트가 오면 `RemainingText`와 `SpinButton`을 다시 그리고, "내일 다시 돌릴 수 있어요"를 지운다.
    - 회전 중에 오면 무시하고, 멈춘 뒤 한 번 다시 그린다.
  - `UI_RouletteButton`: 자정 이벤트로 `RedDot`을 다시 켠다. 회전 중이면 보류가 풀린 뒤 반영된다.

### 완료 조건 (EditMode 테스트)

- Given 잔액 10, 수량 -5, When 잃을 양을 구한다, Then 5이고 `AppliedAmount`는 -5다.
- Given 잔액 3, 수량 -5, When 잃을 양을 구한다, Then 3이고 `AppliedAmount`는 -3이다. 젬은 0이 되고 음수가 되지 않는다.
- Given 잔액 0, 수량 -5, When 잃을 양을 구한다, Then 0이고 `AppliedAmount`는 0이다. 차감 호출이 없다.
- Given 수량 0, When 반영할 양을 구한다, Then 0이다.
- Given 어제 23:59에 3회째를 쓴 기록, When 오늘 날짜로 남은 횟수를 구한다, Then 3이다(누른 시점의 날짜로 기록됨, ADR).

### 완료 조건 (Play로 확인)

- Given `RouletteTable.asset`의 한 칸 수량을 0으로 바꾸고 그 칸에만 가중치를 준 상태, When 돌린다, Then 멈춘 뒤 HUD 젬은 그대로다. `RemainingText`는 1 줄어 있고, `MessageText`는 "꽝! 다음 기회에"다.
- Given 한 칸 수량을 -5로 바꾸고 그 칸에만 가중치를 준 상태에서 젬이 10개, When 돌린다, Then 회전 중 HUD 젬은 10이다. 멈춘 뒤 5가 되고 "젬 5개를 잃었어요"가 뜬다.
- Given 같은 설정에서 젬이 3개, When 돌린다, Then 멈춘 뒤 HUD 젬은 0이고 "젬 3개를 잃었어요"가 뜬다.
- Given 같은 설정에서 젬이 0개, When 돌린다, Then 젬은 0이고 횟수는 1 줄며 "젬 0개를 잃었어요"가 뜬다.
- Given 0/3으로 창을 열어 둔 상태(기기 시계를 23:59로 맞춤), When 자정이 지난다, Then 바로 `RemainingText`가 "남은 횟수: 3/3"이 된다. `SpinButton`이 다시 켜지고, "내일 다시 돌릴 수 있어요"가 지워지며, HUD `RedDot`이 켜진다.
- Given 0/3으로 창을 닫아 둔 상태, When 자정이 지난다, Then HUD `RedDot`이 바로 켜진다.
- Given 어제의 마지막(3번째) 회전을 자정 직전에 누른 상태, When 자정 뒤에 휠이 멈춘다, Then 결과 문구가 뜨고 `RemainingText`는 "3/3", `RedDot`은 켜져 있다. 회전 중에는 `RemainingText`가 "3/3"으로 미리 바뀌지 않았다(ADR: 누른 날짜로 처리).
- Given 룰렛이 회전 중이고 출석 창도 열린 상태, When 출석 보상(젬)을 받는다, Then 출석 창은 정상 동작하고, HUD 젬은 룰렛이 멈춘 뒤 두 보상이 함께 반영된 값으로 바뀐다(ADR 리스크로 받아들인 동작).
- 테스트를 위해 바꾼 `RouletteTable.asset` 값과 기기 시계는 원래대로 되돌린다.
