# 이슈 1. 출석 창을 열어 7일 보상 보기

> 기준 문서: [issues.md](issues.md), [prd.md](prd.md)

## 시그니처

### 파일 자리

| 타입 | 계층 | 파일 |
| --- | --- | --- |
| `AttendanceReward` | 4.Domain | `Assets/01_Scripts/Outgame/Attendance/4.Domain/AttendanceReward.cs` |
| `AttendanceRewardTableSO` | 4.Domain | `Assets/01_Scripts/Outgame/Attendance/4.Domain/AttendanceRewardTableSO.cs` |
| `AttendanceManager` | 3.Manager | `Assets/01_Scripts/Outgame/Attendance/3.Manager/AttendanceManager.cs` |
| `UI_AttendanceButton` | 1.Presentation | `Assets/01_Scripts/UI/Attendance/UI_AttendanceButton.cs` |
| `UI_AttendancePopup` | 1.Presentation | `Assets/01_Scripts/UI/Attendance/UI_AttendancePopup.cs` |
| `UI_AttendanceSlot` | 1.Presentation | `Assets/01_Scripts/UI/Attendance/UI_AttendanceSlot.cs` |

이 이슈에는 수령이 없으므로 저장소, 유스케이스, 시계는 만들지 않는다.

### 선언

```csharp
// 출석 한 칸의 기획 값(재화 종류와 양). Inspector에서 넣고 코드에서는 읽기만 한다.
[Serializable]
public class AttendanceReward
{
    [SerializeField] private CurrencyType _currencyType;
    [SerializeField] private double _amount;

    public CurrencyType CurrencyType => _currencyType;
    public double Amount => _amount;

    // 이 칸의 보상을 재화 값으로 바꾼다.
    public Currency ToCurrency();
}
```

```csharp
// 1~7일차 출석 보상을 들고 있는 ScriptableObject. Create 메뉴에서 에셋을 만들고 Inspector에서 채운다.
[CreateAssetMenu(fileName = "AttendanceRewardTable", menuName = "Capybara/Attendance Reward Table")]
public class AttendanceRewardTableSO : ScriptableObject
{
    private const int DayCount = 7;

    [SerializeField] private List<AttendanceReward> _rewards = new List<AttendanceReward>();

    public IReadOnlyList<AttendanceReward> Rewards => _rewards;

    // 테이블이 출석 규칙(7줄, 골드·젬만, 양은 0보다 큰 유한한 수)에 맞는지 검사한다.
    public void Validate();

    // n일차(1~7)의 보상을 재화 값으로 돌려준다.
    public Currency GetReward(int day);
}
```

```csharp
// 출석 보상 테이블을 들고 화면에 보상을 내주는 매니저. 이 이슈에는 수령 상태가 없다.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    [SerializeField] private AttendanceRewardTableSO _rewardTable;

    // 테이블 연결을 확인하고 검사한다. UI의 Start보다 먼저 끝난다.
    protected override void Awake();

    // n일차(1~7)의 보상.
    public Currency GetReward(int day);
}
```

```csharp
// HUD의 출석 버튼. 누르면 출석 창을 연다. 레드닷은 이슈 5에서 다룬다.
public class UI_AttendanceButton : MonoBehaviour
{
    [SerializeField] private Button _attendanceButton;
    [SerializeField] private UI_AttendancePopup _popup;

    private void Start();
    private void OnAttendanceButtonClicked();
}
```

```csharp
// 출석 창. 7칸에 보상을 채우고 CloseButton으로만 닫는다.
public class UI_AttendancePopup : MonoBehaviour
{
    [SerializeField] private Button _closeButton;
    [SerializeField] private UI_AttendanceSlot[] _slots;   // Slot1~Slot7 순서
    [SerializeField] private Sprite _goldSprite;            // UI_ic_gold
    [SerializeField] private Sprite _gemSprite;             // UI_ic_gem

    // 창을 연다. 루트 오브젝트를 켠다.
    public void Open();

    private void Start();   // 칸마다 GetReward(day)를 받아 그리고, 닫기 버튼을 연결한다
    private void Close();   // 루트 오브젝트를 끈다
}
```

```csharp
// 출석 창의 한 칸. 몇 일차인지와 보상(아이콘·양)을 그린다.
public class UI_AttendanceSlot : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _dayText;     // Day: "{day}일차\n+{양} {골드|젬}"
    [SerializeField] private Image _coinImage;             // Coin
    [SerializeField] private TextMeshProUGUI _amountText;  // Amount: 양

    // 이 칸이 몇 일차이고 무엇을 주는지 그린다.
    public void SetReward(int day, Currency reward, Sprite icon);
}
```

- `Day`·`Amount`의 글자 형식은 프리팹에 들어 있는 예시 문구를 따른다. 예시는 `Day`가 "1일차\n+100 골드", `Amount`가 "100"이다.
- 프리팹 예시의 값은 기획 값과 다르므로 실제 값은 테이블에서 읽는다.

### 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `AttendanceReward.ToCurrency` | 재화 종류가 정의되지 않은 값이거나 `Length` | `ArgumentOutOfRangeException` (`Currency` 생성자) |
| `AttendanceReward.ToCurrency` | 양이 음수, NaN, 무한대 | `ArgumentOutOfRangeException` (`Currency` 생성자) |
| `AttendanceRewardTableSO.Validate` | 줄 수가 7이 아님 | `InvalidOperationException` (메시지에 줄 수) |
| `AttendanceRewardTableSO.Validate` | `null` 줄이 있음 | `InvalidOperationException` (메시지에 일차) |
| `AttendanceRewardTableSO.Validate` | 재화 종류가 `Gold`·`Gem`이 아님 (`Ruby`, `Length`, 정의 밖 값) | `InvalidOperationException` (메시지에 일차와 종류) |
| `AttendanceRewardTableSO.Validate` | 양이 0 이하, NaN, 무한대 | `InvalidOperationException` (메시지에 일차와 양) |
| `AttendanceRewardTableSO.GetReward` | `day`가 1보다 작거나 7보다 큼 | `ArgumentOutOfRangeException` |
| `AttendanceManager.Awake` | `_rewardTable`이 연결되지 않음 | `InvalidOperationException` |
| `AttendanceManager.Awake` | 테이블 검사 실패 | `Validate`의 예외가 그대로 올라감 |
| `AttendanceManager.Awake` | 중복 인스턴스 | 검사하지 않고 돌아감 (`UpgradeManager`와 같음) |

### PRD와 다르게 정한 것

| PRD | 이 이슈에서 정한 것 | 이유 |
| --- | --- | --- |
| ADR-6: `AttendanceManager`가 `Awake`에서 테이블을 검사한다 | 검사 규칙은 `AttendanceRewardTableSO.Validate()`에 둔다. 매니저 `Awake`는 그것을 부른다. | 아웃게임 규칙이 "도메인 규칙은 모두 4.Domain"이다. 또 EditMode 테스트로 확인할 수 있다. |
| ADR-6: `AttendanceManager.GetReward(int day)` | 이름은 그대로 둔다. 실제 계산은 `AttendanceRewardTableSO.GetReward(day)`가 하고, 매니저는 넘겨주기만 한다. | 일차 → 목록 위치 변환과 범위 검사를 테스트할 수 있게 한다. |
| ADR-4: 로그인하지 않았으면 LoginScene을 연다 | 이슈 3으로 미룬다. | 이 이슈에는 계정별 저장이 없다. |

## Play로 확인

> 2026-12-08 확인. 테스트 계정 `playtest@capybara.dev`로 로그인해 GameScene에서 확인했다.
> 클릭은 `ExecuteEvents.pointerClickHandler`로 보냈다. Editor가 포커스를 잃어 시뮬레이션한 포인터의 누름이 입력 시스템에 들어가지 않았기 때문이다. 그 좌표의 레이캐스트 맨 위가 대상 버튼인지는 따로 확인했다.

- [x] Given GameScene에 로그인한 상태로 들어왔을 때
  When HUD의 `AttendanceButton`을 누르면
  Then 출석 창이 열린다.
  - 결과: 버튼 중심(995, 2342)의 레이캐스트 맨 위가 `AttendanceButton`이다. 클릭하면 `UI_AttendancePopup`이 켜진다.
- [x] Given 출석 창이 열려 있을 때
  When 칸을 보면
  Then 1~7일차 칸에 `Day`가 적혀 있고, 보상 종류에 맞는 아이콘(골드 `UI_ic_gold`, 젬 `UI_ic_gem`)과 표의 양이 보인다.
  - 결과: 각 칸에 젬 10, 젬 10, 골드 100, 골드 100, 골드 200, 젬 10, 젬 30이 보이고 아이콘도 종류와 맞다.
  - 프리팹의 `Day`는 넘침 방식이 Linked라서, 둘째 줄("+10 젬")은 `Amount`에 이어서 보인다.
- [x] Given 출석 창이 열려 있을 때
  When `CloseButton`을 누르면
  Then 창이 닫힌다.
  - 결과: 닫힌다. 다시 누르면 다시 열린다.
- [x] Given 출석 창이 열려 있을 때
  When 창 바깥을 누르면
  Then 창이 닫히지 않는다.
  - 결과: 위·아래·왼쪽 바깥 세 곳 모두 팝업 루트가 클릭을 받고, 창은 열린 채로 있다.
- [x] Given 테이블이 6줄이거나, 양이 0이거나, 재화 종류가 `Ruby`이거나, 테이블이 연결되지 않았을 때
  When Play를 시작하면
  Then `AttendanceManager.Awake`에서 무엇이 잘못됐는지 적힌 예외가 Console에 난다.
  - 검사 규칙 자체는 아래 `Validate` 시나리오가 맡는다. Play에서는 매니저가 검사를 부르는지와 테이블이 연결되지 않은 경우를 확인한다.
  - 결과: 네 경우 모두 `InvalidOperationException`이 난다. 메시지는 차례로 "7줄이어야 합니다. 지금 줄 수: 6", "2일차 양은 0보다 큰 유한한 수여야 합니다: 0", "4일차 재화 종류는 골드나 젬이어야 합니다: Ruby", "AttendanceRewardTableSO가 연결되지 않았습니다."다.
  - 확인한 뒤 테이블과 참조는 원래대로 되돌렸다.

## 테스트 시나리오

- 테스트 파일: `Assets/01_Scripts/Tests/Editor/Attendance/`
- 준비 방법
  - `AttendanceReward`는 `UpgradeTests`처럼 `JsonUtility.FromJson`으로 만든다.
  - 테이블은 `ScriptableObject.CreateInstance<AttendanceRewardTableSO>()`로 만들고 `JsonUtility.FromJsonOverwrite`로 채운다.
- 기획 테이블: 젬 10, 젬 10, 골드 100, 골드 100, 골드 200, 젬 10, 젬 30

### 정상

- [x] [정상] `AttendanceReward.ToCurrency` — 젬 10이면 `new Currency(CurrencyType.Gem, 10)`과 같다.
- [x] [정상] `AttendanceReward.ToCurrency` — 골드 100이면 `new Currency(CurrencyType.Gold, 100)`과 같다.
- [x] [정상] `AttendanceRewardTableSO.Validate` — 기획 테이블이면 예외 없이 끝난다.
- [x] [정상] `AttendanceRewardTableSO.Rewards` — 기획 테이블이면 넣은 순서대로 7줄을 돌려준다.
- [x] [정상] `AttendanceRewardTableSO.GetReward` — 기획 테이블에서 `day` 1이면 `new Currency(CurrencyType.Gem, 10)`이다.
- [x] [정상] `AttendanceRewardTableSO.GetReward` — 기획 테이블에서 `day` 5이면 `new Currency(CurrencyType.Gold, 200)`이다.

### 경계

- [x] [경계] `AttendanceRewardTableSO.GetReward` — 기획 테이블에서 `day` 7이면 `new Currency(CurrencyType.Gem, 30)`이다.
- [x] [경계] `AttendanceRewardTableSO.Validate` — 한 줄의 양이 `double.Epsilon`(0보다 큰 가장 작은 수)이면 예외 없이 끝난다.
- [x] [경계] `AttendanceReward.ToCurrency` — 골드 0이면 `new Currency(CurrencyType.Gold, 0)`이다. 0을 막는 것은 `Validate`의 일이다.
- [x] [경계] `AttendanceRewardTableSO.Validate` — `_rewards` 목록이 `null`이면 `InvalidOperationException`을 던진다. (ac-verifier 제안)
- [x] [경계] `AttendanceRewardTableSO.GetReward` — 기획 테이블에서 `day` -1이면 `ArgumentOutOfRangeException`을 던진다. (ac-verifier 제안)

### 예외

- [x] [예외] `AttendanceReward.ToCurrency` — 재화 종류가 `CurrencyType.Length`이면 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `AttendanceReward.ToCurrency` — 재화 종류가 `(CurrencyType)99`이면 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `AttendanceReward.ToCurrency` — 양이 -1이면 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `AttendanceReward.ToCurrency` — 양이 `double.NaN`이면 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `AttendanceReward.ToCurrency` — 양이 `double.PositiveInfinity`이면 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 줄이 0개면 `InvalidOperationException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 기획 테이블에서 7일차 줄을 뺀 6줄이면 `InvalidOperationException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 기획 테이블에 젬 10을 하나 더한 8줄이면 `InvalidOperationException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 3일차 줄이 `null`이면 `InvalidOperationException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 4일차 재화 종류가 `CurrencyType.Ruby`이면 `InvalidOperationException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 4일차 재화 종류가 `CurrencyType.Length`이면 `InvalidOperationException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 4일차 재화 종류가 `(CurrencyType)99`이면 `InvalidOperationException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 4일차 재화 종류가 `CurrencyType.Ruby`이면 예외 메시지에 "4"가 들어 있다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 2일차 양이 0이면 `InvalidOperationException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 2일차 양이 -10이면 `InvalidOperationException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 2일차 양이 `double.NaN`이면 `InvalidOperationException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 2일차 양이 `double.PositiveInfinity`이면 `InvalidOperationException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.GetReward` — 기획 테이블에서 `day` 0이면 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.GetReward` — 기획 테이블에서 `day` 8이면 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `AttendanceRewardTableSO.Validate` — 3일차 줄이 `null`이면 예외 메시지에 "3일차"가 들어 있다. (ac-verifier 제안)
- [x] [예외] `AttendanceRewardTableSO.Validate` — 4일차 재화 종류가 `CurrencyType.Ruby`이면 예외 메시지에 "4일차"와 "Ruby"가 둘 다 들어 있다. (ac-verifier 제안)
- [x] [예외] `AttendanceRewardTableSO.Validate` — 2일차 양이 0이면 예외 메시지에 "2일차"와 "0"이 둘 다 들어 있다. (ac-verifier 제안)
- [x] [예외] `AttendanceRewardTableSO.Validate` — 기획 테이블에서 7일차 줄을 뺀 6줄이면 예외 메시지에 "6"이 들어 있다. (ac-verifier 제안)
