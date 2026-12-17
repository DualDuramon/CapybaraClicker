
using Cysharp.Threading.Tasks;
using System;
using UnityEngine;

public class PlayerDataManager : SingletonBehaviour<PlayerDataManager>
{
    private PlayerDataRepository _dataRepository;

    public ICurrencyRepository CurrencyRepository => _dataRepository;
    public IUpgradeRepository UpgradeRepository => _dataRepository;

    private const int MaxLoadAttempts = 3;
    private float[] _retryDelaySeconds = { 1f, 2f };


    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }

    public async UniTask LoadAsync()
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
}