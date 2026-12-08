using UnityEngine;
using UnityEngine.UI;

// HUD의 출석 버튼. 누르면 출석 창을 열고, 출석이 바뀔 때마다 레드닷을 켜고 끄며, 들어올 때 받을 보상이 있으면 창을 한 번 자동으로 연다.
public class UI_AttendanceButton : MonoBehaviour
{
    [SerializeField] private Button _attendanceButton;
    [SerializeField] private UI_AttendancePopup _popup;
    // HUD의 RedDot 오브젝트. 받을 보상이 있을 때만 켠다.
    [SerializeField] private GameObject _redDot;

    // 버튼과 출석 변경을 구독하고, 레드닷을 한 번 그린 뒤, 받을 수 있으면 창을 한 번 연다.
    private void Start()
    {
        // 버튼을 누르면 출석 창을 열도록 연결한다.
        _attendanceButton.onClick.AddListener(OnAttendanceButtonClicked);

        // 로그인하지 않아 매니저에 출석이 없으면 구독도 그리기도 하지 않는다. 매니저가 LoginScene을 연다.
        if (AttendanceManager.Instance == null || AttendanceManager.Instance.Get() == null)
        {
            return;
        }

        // 출석이 바뀔 때마다 레드닷을 다시 그리도록 구독하고, 처음 한 번 그린다.
        AttendanceManager.Instance.OnAttendanceChanged += RefreshRedDot;
        RefreshRedDot(AttendanceManager.Instance.Get());

        // 들어올 때 받을 보상이 있으면 창을 한 번 자동으로 연다. 자정 갱신에서는 열지 않는다.
        if (AttendanceManager.Instance.GetStatus() == AttendanceStatus.Claimable)
        {
            _popup.Open();
        }
    }

    // 구독을 해제한다.
    private void OnDestroy()
    {
        // Start에서 구독한 이벤트를 해제한다. 매니저가 먼저 파괴된 경우는 건너뛴다.
        if (AttendanceManager.Instance != null)
        {
            AttendanceManager.Instance.OnAttendanceChanged -= RefreshRedDot;
        }
    }

    // 받을 수 있을 때만 레드닷을 켠다.
    private void RefreshRedDot(IReadOnlyAttendance attendance)
    {
        // 판정은 매니저에게 묻고, 받을 수 있으면 켜고 아니면 끈다.
        _redDot.SetActive(AttendanceManager.Instance.GetStatus() == AttendanceStatus.Claimable);
    }

    private void OnAttendanceButtonClicked()
    {
        // 출석 창을 연다.
        _popup.Open();
    }
}
