using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 공지 목록의 한 줄을 표시한다.
public class UI_NoticeItem : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private TextMeshProUGUI _titleText;
    [SerializeField] private UI_NoticeTag _tag;
    [SerializeField] private GameObject _descriptionObject;
    [SerializeField] private GameObject _unreadDot;

    public void Bind(Notice notice, Action<Notice> onClick)
    {
        // 제목과 종류별 태그를 표시하고 사용하지 않는 요소를 숨긴다.
        _titleText.text = notice.Title;
        _tag.Set(notice.Type);
        _descriptionObject.SetActive(false);
        _unreadDot.SetActive(false);
        // 재사용 시 기존 클릭 연결을 교체한다.
        _button.onClick.RemoveAllListeners();
        _button.onClick.AddListener(() => onClick(notice));
    }
}
