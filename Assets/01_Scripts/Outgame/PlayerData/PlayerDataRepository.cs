using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using UnityEngine;

//흩어져있는 Repository를 하나로 합쳐주기 위함. 이는 네트워크에서 한번에 저장하고 한번에 불러오기 위함
//저장 규칙: Gold·업그레이드는 마지막 변경 후 2초, 또는 마지막 저장 후 4초 중 먼저 오는 때에 저장하고, Gem은 즉시 저장한다. 바뀐 게 없으면 저장하지 않는다.
public class PlayerDataRepository : ICurrencyRepository, IUpgradeRepository
{
    private PlayerData _data = new PlayerData();

    private const double SaveDelayAfterChangeSeconds = 2f; // 재화 변경 이후 이 시간초 안에 서버에 저장
    private const double MaxSaveIntervalSeconds = 3f; //이 시간초안에는 최소 1번 서버에 저장.

    private bool _isDirty;

    //Gem처럼 바로 저장해야 하는 변경이 있는지
    private bool _hasUrgentChange;

    //저장 루프가 돌고 있는지. 루프는 하나만 돌려서 POST가 겹치지 않게 한다.
    private bool _isSaveLoopRunning;

    private double _lastChangeTime;

    //마지막으로 서버에 보낸 시각. 실패해도 갱신해서 실패 직후 매 프레임 재시도하지 않게 한다.
    private double _lastSaveTime;

    //서버 로드
    public async UniTask LoadAsync()
    {
        ServerResponse response = await ServerAPI.GetAsync("/player");

        if (response.IsSuccess)
        {
            _data = JsonConvert.DeserializeObject<PlayerData>(response.Body);

            //불러온 순간을 서버와 맞춘 시각으로 본다.
            _lastSaveTime = Time.realtimeSinceStartupAsDouble;
        }
        else
        {
            throw new Exception("서버 데이터 로드에 실패함!");
        }
    }

    void ICurrencyRepository.Save(Currency currency)
    {
        //값이 그대로면 바뀐 게 없으므로 저장하지 않는다.
        if (_data.currencies.TryGetValue(currency.Type, out double saved) && saved == currency.Amount)
        {
            return;
        }

        //메모리의 데이터를 고치고, Gem이면 즉시 저장하도록 표시한다.
        _data.currencies[currency.Type] = currency.Amount;
        MarkDirty(currency.Type == CurrencyType.Gem);
    }

    Currency ICurrencyRepository.Load(CurrencyType type)
    {
        return new Currency(type, _data.currencies.GetValueOrDefault(type));
    }

    void IUpgradeRepository.Save(Upgrade upgrade)
    {
        //레벨이 그대로면 바뀐 게 없으므로 저장하지 않는다.
        if (_data.upgradeLevels.TryGetValue(upgrade.Type, out int saved) && saved == upgrade.Level)
        {
            return;
        }

        //메모리의 데이터를 고치고 Gold와 같은 규칙으로 저장한다.
        _data.upgradeLevels[upgrade.Type] = upgrade.Level;
        MarkDirty(false);
    }

    Upgrade IUpgradeRepository.Load(UpgradeSpec spec)
    {
        return new Upgrade(spec, _data.upgradeLevels.GetValueOrDefault(spec.Type));
    }

    //변경을 기록하고, 저장 루프가 멈춰 있으면 깨운다.
    private void MarkDirty(bool isUrgent)
    {
        //변경 시각과 긴급 여부를 남긴다.
        _isDirty = true;
        _hasUrgentChange |= isUrgent;
        _lastChangeTime = Time.realtimeSinceStartupAsDouble;

        if (!_isSaveLoopRunning)
        {
            RunSaveLoopAsync().Forget();
        }
    }

    //보내지 않은 변경이 있는 동안 매 프레임 저장할 때인지 보고, 때가 되면 서버에 보낸다.
    private async UniTaskVoid RunSaveLoopAsync()
    {
        _isSaveLoopRunning = true;

        while (_isDirty)
        {
            //Gem 변경이 있거나, 마지막 변경 후 2초 또는 마지막 저장 후 4초가 지났는지 본다.
            double now = Time.realtimeSinceStartupAsDouble;
            bool isQuietLongEnough = now - _lastChangeTime >= SaveDelayAfterChangeSeconds;
            bool isSaveOverdue = now - _lastSaveTime >= MaxSaveIntervalSeconds;

            if (!_hasUrgentChange && !isQuietLongEnough && !isSaveOverdue)
            {
                await UniTask.Yield();
                continue;
            }

            //보내는 순간의 데이터를 직렬화하고 표시를 지운다. 보내는 동안 생긴 변경은 다시 표시되어 다음 바퀴에 보낸다.
            string json = JsonConvert.SerializeObject(_data); //JsonUtility는 Dictionary의 직렬화가 안됨. 따라서 JsonConvert를 사용. 왜 List안씀? => 서버에서 데이터 읽을때 인덱스의 의미가 숫자(0, 1,...)라 확인이 안되서
            _isDirty = false;
            _hasUrgentChange = false;
            _lastSaveTime = now;

            ServerResponse response = await ServerAPI.PostAsync("/player", json);

            if (response.IsSuccess)
            {
                Debug.Log("플레이어 데이터 서버 저장 완료");
            }
            else
            {
                //실패하면 다시 보내야 하므로 표시를 되살린다. 긴급 표시는 되살리지 않아 4초 규칙으로 재시도한다.
                Debug.LogError("플레이어 데이터 저장 실패함!");
                _isDirty = true;
            }
        }

        _isSaveLoopRunning = false;
    }
}
