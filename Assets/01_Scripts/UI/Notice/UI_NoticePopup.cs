using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

// 공지를 불러와 목록과 상세 창을 연결한다.
public class UI_NoticePopup : MonoBehaviour
{
    [SerializeField] private Button _closeButton;
    [SerializeField] private Transform _content;
    [SerializeField] private UI_NoticeItem _itemPrefab;
    [SerializeField] private GameObject _noticeList;
    [SerializeField] private GameObject _loadingText;
    [SerializeField] private GameObject _errorText;
    [SerializeField] private UI_NoticeDetailPopup _detailPopup;
    private CancellationTokenSource _loadCts;

    public void Open()
    {
        // 저장된 목록이 있으면 바로 표시한다.
        gameObject.SetActive(true);
        if (NoticeManager.Instance.HasLoaded)
        {
            Render(NoticeManager.Instance.Notices);
            return;
        }
        // 첫 읽기의 진행 상태를 표시한다.
        _noticeList.SetActive(false);
        _loadingText.SetActive(true);
        _errorText.SetActive(false);
        LoadAsync().Forget();
    }

    private async UniTaskVoid LoadAsync()
    {
        // 이전 요청을 취소하고 창 수명에 연결한 요청을 시작한다.
        _loadCts?.Cancel();
        var requestCts = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        _loadCts = requestCts;
        CancellationToken token = requestCts.Token;
        try
        {
            bool ok = await NoticeManager.Instance.TryRefreshAsync(token);
            if (token.IsCancellationRequested)
            {
                return;
            }
            // 로딩 문구를 끄고 실패면 오류 문구를, 성공이면 목록을 보인다.
            _loadingText.SetActive(false);
            if (!ok)
            {
                _noticeList.SetActive(false);
                _errorText.SetActive(true);
            }
            else
            {
                Render(NoticeManager.Instance.Notices);
            }
        }
        finally
        {
            // 요청이 끝났으니 이 요청의 토큰 소스를 정리한다.
            if (_loadCts == requestCts)
            {
                _loadCts = null;
            }
            requestCts.Dispose();
        }
    }

    private void Start()
    {
        // 버튼과 목록 변경을 연결하고 먼저 도착한 데이터도 표시한다.
        _closeButton.onClick.AddListener(Close);
        NoticeManager.Instance.OnNoticesChanged += Render;
        if (NoticeManager.Instance.HasLoaded)
        {
            Render(NoticeManager.Instance.Notices);
        }
    }

    private void OnDestroy()
    {
        // 구독과 남은 요청을 정리한다.
        if (NoticeManager.Instance != null)
        {
            NoticeManager.Instance.OnNoticesChanged -= Render;
        }
        _loadCts?.Cancel();
    }

    private void Close()
    {
        // 진행 중인 요청을 취소하고 창을 숨긴다.
        _loadCts?.Cancel();
        _loadingText.SetActive(false);
        gameObject.SetActive(false);
    }

    private void Render(IReadOnlyList<Notice> notices)
    {
        // 닫힌 창은 열 때 갱신한다.
        if (!gameObject.activeInHierarchy)
        {
            return;
        }
        // 상태 문구와 기존 항목을 정리한다.
        _loadingText.SetActive(false);
        _errorText.SetActive(false);
        _noticeList.SetActive(true);
        foreach (Transform child in _content)
        {
            Destroy(child.gameObject);
        }
        // 각 공지 항목을 상세 창에 연결한다.
        foreach (Notice notice in notices)
        {
            UI_NoticeItem item = Instantiate(_itemPrefab, _content);
            item.Bind(notice, _detailPopup.Open);
        }
    }
}
