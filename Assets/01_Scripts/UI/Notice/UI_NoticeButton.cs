using UnityEngine;
using UnityEngine.UI;

// HUD에서 공지 창을 열고 입장 시 한 번 표시한다.
public class UI_NoticeButton : MonoBehaviour
{
    [SerializeField] private Button _noticeButton;
    [SerializeField] private UI_NoticePopup _popup;

    private void Start()
    {
        // 클릭을 연결하고 최초 공지 창을 연다.
        _noticeButton.onClick.AddListener(_popup.Open);
        _popup.Open();
    }

    private void OnDestroy()
    {
        // 등록한 클릭 연결을 해제한다.
        _noticeButton.onClick.RemoveListener(_popup.Open);
    }
}
