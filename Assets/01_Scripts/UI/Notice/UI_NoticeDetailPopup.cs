using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 선택한 공지의 제목과 종류, 본문을 표시한다.
public class UI_NoticeDetailPopup : MonoBehaviour
{
    private const string BodyPlaceholder = "공지사항";

    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _listButton;
    [SerializeField] private TextMeshProUGUI _subjectText;
    [SerializeField] private TextMeshProUGUI _bodyText;
    [SerializeField] private UI_NoticeTag _tag;
    [SerializeField] private GameObject _dateObject;

    private void Awake()
    {
        // 처음 활성화될 때 닫기 버튼을 연결한다.
        _closeButton.onClick.AddListener(Close);
        _listButton.onClick.AddListener(Close);
    }

    public void Open(Notice notice)
    {
        // 창을 열고 제목과 종류별 태그를 표시한다. 서버에 날짜가 없으므로 날짜만 숨긴다.
        gameObject.SetActive(true);
        _subjectText.text = notice.Title;
        _tag.Set(notice.Type);
        // 본문을 표시하고 비어 있으면 플레이스홀더를 보인다.
        _bodyText.text = string.IsNullOrWhiteSpace(notice.Description) ? BodyPlaceholder : notice.Description;
        _dateObject.SetActive(false);
    }

    private void Close()
    {
        // 상세 창을 닫는다.
        gameObject.SetActive(false);
    }
}
