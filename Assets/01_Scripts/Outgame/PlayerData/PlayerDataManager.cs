using Cysharp.Threading.Tasks;
using System;
using UnityEngine;

public class PlayerDataManager : SingletonBehaviour<PlayerDataManager>
{
    private PlayerDataRepository _dataRepository;

    public ICurrencyRepository CurrencyRepository => _dataRepository;
    public IUpgradeRepository UpgradeRepository => _dataRepository;

    // 로그인 때 서버에서 받아 둔 업그레이드 기획 테이블. 받지 못했으면 null이고, 그때 UpgradeManager는 SO를 쓴다.
    public UpgradeSpecTableDTO UpgradeSpecTable { get; private set; }

    private const int MaxLoadAttempts = 3;
    private float[] _retryDelaySeconds = { 1f, 2f };


    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }

    // 로그인 화면이 기다리는 불러오기. 플레이어 데이터와 업그레이드 기획 테이블을 GameScene을 열기 전에 받아 둔다.
    public async UniTask LoadAsync()
    {
        // 플레이어 데이터는 꼭 있어야 하므로 실패하면 예외를 그대로 올려 로그인 화면이 알리게 한다.
        await LoadPlayerDataAsync();

        // 기획 테이블은 SO로 대신할 수 있으므로 실패해도 로그인을 막지 않는다.
        await LoadUpgradeSpecTableAsync();
    }

    private async UniTask LoadPlayerDataAsync()
    {
        string token = AccountManager.Instance.AccessToken;
        for (int attempt = 0; attempt < MaxLoadAttempts; attempt++)
        {
            try
            {
                var repository = new PlayerDataRepository(token);
                await repository.LoadAsync();
                _dataRepository = repository;
                return;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"플레이어 데이터 불러오기 실패 ({attempt + 1}/{MaxLoadAttempts}): {e.Message}");
                if (attempt < MaxLoadAttempts - 1)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(_retryDelaySeconds[attempt]));
                }
            }
        }

        throw new Exception("서버 데이터 불러오기 실패!");
    }

    // 업그레이드 기획 테이블을 받아 둔다. 실패하면 경고를 남기고 null로 두어 UpgradeManager가 SO를 쓰게 한다.
    private async UniTask LoadUpgradeSpecTableAsync()
    {
        // 이전 로그인에서 받아 둔 값이 남지 않도록 먼저 비운다.
        UpgradeSpecTable = null;

        // 서버에서 테이블을 받는다. 네트워크·JSON 실패는 SO로 대신할 이유로 본다.
        try
        {
            UpgradeSpecTable = await new HttpUpgradeSpecTableRepository().LoadAsync();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"업그레이드 서버 테이블을 받지 못해 SO를 쓴다. {e.Message}");
        }
    }
}
