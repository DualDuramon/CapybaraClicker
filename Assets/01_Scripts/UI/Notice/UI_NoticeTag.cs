using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 공지 종류에 맞는 태그 문구와 배경 색(스프라이트)을 표시한다. 목록 항목과 상세 창이 함께 쓴다.
public class UI_NoticeTag : MonoBehaviour
{
    [SerializeField] private Image _background;
    [SerializeField] private TextMeshProUGUI _labelText;
    // Notice_Tag_Notice(붉은색).
    [SerializeField] private Sprite _noticeSprite;
    // Notice_Tag_Event(보라색).
    [SerializeField] private Sprite _eventSprite;
    // Notice_Tag_Update(파란색).
    [SerializeField] private Sprite _updateSprite;

    public void Set(NoticeType type)
    {
        // 종류에 맞는 문구와 배경 스프라이트를 고른다. 모르는 값은 공지로 그린다.
        switch (type)
        {
            case NoticeType.Event:
                _labelText.text = "이벤트";
                _background.sprite = _eventSprite;
                break;
            case NoticeType.Update:
                _labelText.text = "업데이트";
                _background.sprite = _updateSprite;
                break;
            default:
                _labelText.text = "공지";
                _background.sprite = _noticeSprite;
                break;
        }
    }
}
