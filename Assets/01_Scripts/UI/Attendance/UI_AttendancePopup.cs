using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 출석 창. 7칸에 보상을 채우고, 수령 버튼과 안내 문구와 칸 상태를 출석이 바뀔 때마다 그린다. CloseButton으로만 닫는다.
public class UI_AttendancePopup : MonoBehaviour
{
    [SerializeField] private Button _closeButton;
    // Slot1~Slot7 순서.
    [SerializeField] private UI_AttendanceSlot[] _slots;
    // UI_ic_gold.
    [SerializeField] private Sprite _goldSprite;
    // UI_ic_gem.
    [SerializeField] private Sprite _gemSprite;
    [SerializeField] private Button _claimButton;
    [SerializeField] private TextMeshProUGUI _messageText;

    private ClaimAttendanceRewardUseCase _claimUseCase;

    // 창을 연다. 루트 오브젝트를 켠다.
    public void Open()
    {
        // 테이블이 준비된 뒤 처음 켤 때 Start가 불려 칸을 채운다.
        AttendanceManager manager = AttendanceManager.Instance;
        if (manager != null && manager.IsReady)
        {
            gameObject.SetActive(true);
        }
    }

    // 칸마다 GetReward(day)를 받아 그리고, 닫기·수령 버튼을 연결하고, 출석 변경을 구독해 처음 한 번 그린다.
    private void Start()
    {
        // 창은 닫기 버튼으로만 닫는다.
        _closeButton.onClick.AddListener(Close);

        for (int i = 0; i < _slots.Length; i++)
        {
            // 칸 순서는 0부터, 일차는 1부터 센다.
            int day = i + 1;
            Currency reward = AttendanceManager.Instance.GetReward(day);

            // 보상 종류에 맞는 아이콘을 골라 칸에 그린다. 테이블 검사로 골드·젬만 들어온다.
            Sprite icon = reward.Type == CurrencyType.Gold ? _goldSprite : _gemSprite;
            _slots[i].SetReward(day, reward, icon);
        }

        // 수령 버튼을 연결하고 출석이 바뀔 때마다 다시 그리도록 구독한 뒤, 처음 한 번 그린다.
        _claimUseCase = new ClaimAttendanceRewardUseCase();
        _claimButton.onClick.AddListener(OnClaimButtonClicked);
        AttendanceManager.Instance.OnAttendanceChanged += Refresh;
        Refresh(AttendanceManager.Instance.Get());
    }

    // 구독을 해제한다.
    private void OnDestroy()
    {
        // Start에서 구독한 이벤트를 해제한다. 매니저가 먼저 파괴된 경우는 건너뛴다.
        if (AttendanceManager.Instance != null)
        {
            AttendanceManager.Instance.OnAttendanceChanged -= Refresh;
        }
    }

    // 수령 버튼을 누르면 보상을 받는다.
    private void OnClaimButtonClicked()
    {
        // 기록과 재화 지급은 유스케이스에 맡기고, 화면은 이벤트로 갱신된다.
        _claimUseCase.Execute();
    }

    // 수령 버튼 활성화, 안내 문구, 칸 상태를 그린다.
    private void Refresh(IReadOnlyAttendance attendance)
    {
        // 날짜는 매니저의 시계가 쥐고 있으므로 판정, 받을 칸, 체크 칸 수는 매니저에게 묻는다.
        AttendanceStatus status = AttendanceManager.Instance.GetStatus();
        int nextDay = AttendanceManager.Instance.GetNextDay();
        int checkedCount = AttendanceManager.Instance.GetCheckedCount();

        // 받을 수 있을 때만 수령 버튼을 누를 수 있다.
        _claimButton.interactable = _claimUseCase.CanExecute();

        // 받을 수 있으면 수령을 권하고, 아니면 내일 오라고 안내한다.
        _messageText.text = status == AttendanceStatus.Claimable ? "오늘의 보상을 받으세요!" : "내일 다시 와 주세요";

        // 칸마다 받을 칸인지, 이미 받은 칸인지 정해 그린다.
        for (int i = 0; i < _slots.Length; i++)
        {
            int day = i + 1;
            bool isClaimable = status == AttendanceStatus.Claimable && day == nextDay;
            bool isClaimed = day <= checkedCount;
            _slots[i].SetState(isClaimable, isClaimed);
        }
    }

    // 루트 오브젝트를 끈다.
    private void Close()
    {
        // 창을 끈다.
        gameObject.SetActive(false);
    }
}
