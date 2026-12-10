using UnityEngine;
using UnityEngine.UI;

// HUD의 출석 버튼. 누르면 출석 창을 열고, 출석이 바뀔 때마다 레드닷을 켜고 끄며, 들어올 때 받을 보상이 있으면 창을 한 번 자동으로 연다.
public class UI_AttendanceButton : MonoBehaviour
{
    [SerializeField] private Button _attendanceButton;
    [SerializeField] private UI_AttendancePopup _popup;
    // HUD의 RedDot 오브젝트. 받을 보상이 있을 때만 켠다.
    [SerializeField] private GameObject _redDot;

    private bool _checkedInitialReward;

    // 버튼과 출석 변경을 구독하고, CSV가 준비됐는지 처음 확인한다.
    private void Start()
    {
        // 버튼을 누르면 출석 창을 열도록 연결한다.
        _attendanceButton.onClick.AddListener(OnAttendanceButtonClicked);

        // CSV를 아직 받지 않았더라도, 준비되는 즉시 아이콘을 갱신하도록 구독한다.
        AttendanceManager manager = AttendanceManager.Instance;
        if (manager != null)
        {
            manager.OnAttendanceChanged += Refresh;
        }

        Refresh(manager?.Get());
    }

    // 구독을 해제한다.
    private void OnDestroy()
    {
        // Start에서 구독한 이벤트를 해제한다. 매니저가 먼저 파괴된 경우는 건너뛴다.
        if (AttendanceManager.Instance != null)
        {
            AttendanceManager.Instance.OnAttendanceChanged -= Refresh;
        }

        _attendanceButton.onClick.RemoveListener(OnAttendanceButtonClicked);
    }

    // 테이블이 준비되면 아이콘을 열고 받을 보상이 있을 때만 레드닷을 켠다.
    private void Refresh(IReadOnlyAttendance attendance)
    {
        // 다운로드 중이거나 실패했으면 아이콘을 누를 수 없다.
        AttendanceManager manager = AttendanceManager.Instance;
        bool isReady = manager != null && manager.IsReady;
        bool isClaimable = isReady && manager.GetStatus() == AttendanceStatus.Claimable;
        _attendanceButton.interactable = isReady;
        _redDot.SetActive(isClaimable);

        // 처음 준비됐을 때에만 오늘 받을 보상이 있는지 확인해 자동으로 연다.
        if (isReady && !_checkedInitialReward)
        {
            _checkedInitialReward = true;
            if (isClaimable)
            {
                _popup.Open();
            }
        }
    }

    private void OnAttendanceButtonClicked()
    {
        // 출석 창을 연다.
        _popup.Open();
    }
}
