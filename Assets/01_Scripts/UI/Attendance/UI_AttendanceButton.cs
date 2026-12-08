using UnityEngine;
using UnityEngine.UI;

// HUD의 출석 버튼. 누르면 출석 창을 연다. 레드닷은 이슈 5에서 다룬다.
public class UI_AttendanceButton : MonoBehaviour
{
    [SerializeField] private Button _attendanceButton;
    [SerializeField] private UI_AttendancePopup _popup;

    private void Start()
    {
        // 버튼을 누르면 출석 창을 열도록 연결한다.
        _attendanceButton.onClick.AddListener(OnAttendanceButtonClicked);
    }

    private void OnAttendanceButtonClicked()
    {
        // 출석 창을 연다.
        _popup.Open();
    }
}
