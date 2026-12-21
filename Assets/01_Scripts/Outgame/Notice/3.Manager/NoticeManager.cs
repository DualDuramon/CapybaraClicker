using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 공지 목록을 보관하고 주기적으로 갱신한다.
public class NoticeManager : SingletonBehaviour<NoticeManager>
{
    [SerializeField] private float _refreshIntervalMinutes = 10f;
    private INoticeRepository _repository;
    private IReadOnlyList<Notice> _notices = Array.Empty<Notice>();
    private int _loadingCount;
    private int _latestRequestId;
    public IReadOnlyList<Notice> Notices => _notices;
    public bool HasLoaded { get; private set; }
    public event Action<IReadOnlyList<Notice>> OnNoticesChanged;

    protected override void Awake()
    {
        // 단일 인스턴스를 등록하고 저장소를 준비한다.
        base.Awake();
        if (Instance != this)
        {
            return;
        }
        _repository = new SupabaseNoticeRepository();
        if (_refreshIntervalMinutes <= 0f)
        {
            Debug.LogWarning("공지 갱신 간격이 잘못되어 10분으로 설정한다.");
            _refreshIntervalMinutes = 10f;
        }
    }

    public async UniTask<bool> TryRefreshAsync(CancellationToken cancellationToken)
    {
        // 읽기가 완료되면 목록을 교체하고 알린다.
        _loadingCount++;
        int requestId = ++_latestRequestId;
        try
        {
            var notices = await _repository.LoadAllAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            // 그사이 더 새 요청이 시작됐으면 이 응답은 버린다.
            if (requestId != _latestRequestId)
            {
                return false;
            }
            bool changed = notices.Count != _notices.Count;
            for (int i = 0; !changed && i < notices.Count; i++)
            {
                changed = notices[i] != _notices[i];
            }
            if (!changed)
            {
                HasLoaded = true;
                return true;
            }
            _notices = notices.AsReadOnly();
            HasLoaded = true;
            OnNoticesChanged?.Invoke(_notices);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"공지 읽기에 실패했다: {exception}");
            return false;
        }
        finally
        {
            _loadingCount--;
        }
    }

    private void Start()
    {
        // 파괴될 때까지 자동 갱신한다.
        AutoRefreshLoopAsync(destroyCancellationToken).Forget();
    }

    private async UniTaskVoid AutoRefreshLoopAsync(CancellationToken token)
    {
        // 간격마다 읽되 진행 중인 요청은 건너뛴다.
        try
        {
            while (true)
            {
                await UniTask.Delay(TimeSpan.FromMinutes(Mathf.Max(_refreshIntervalMinutes, 0.1f)), cancellationToken: token);
                if (_loadingCount == 0)
                {
                    await TryRefreshAsync(token);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 매니저가 파괴되면 루프를 조용히 끝낸다.
        }
    }
}
