using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using UnityEngine;

//흩어져있는 Repository를 하나로 합쳐주기 위함. 이는 네트워크에서 한번에 저장하고 한번에 불러오기 위함
public class PlayerDataRepository : ICurrencyRepository, IUpgradeRepository
{
    private PlayerData _data = new PlayerData();

    public async UniTask SaveAsyc()
    {
        string json = JsonConvert.SerializeObject(_data); //JsonUtility는 Dictionary의 직렬화가 안됨. 따라서 JsonConvert를 사용. 왜 List안씀? => 서버에서 데이터 읽을때 인덱스의 의미가 숫자(0, 1,...)라 확인이 안되서
        ServerResponse response = await ServerAPI.PostAsync("/player", json);

        if (response.IsSuccess)
        {
            Debug.Log("플레이어 데이터 서버 저장 완료");
        }
        else
        {
            Debug.LogError("플레이어 데이터 저장 실패함!");
        }
    }

    //서버 로드
    public async UniTask LoadAsync()
    {
        ServerResponse response = await ServerAPI.GetAsync("/player");

        if (response.IsSuccess)
        {
            _data = JsonConvert.DeserializeObject<PlayerData>(response.Body);
        }
        else
        {
            throw new Exception("서버 데이터 로드에 실패함!");
        }
    }

    void ICurrencyRepository.Save(Currency currency)
    {
        Debug.Log("저장");
        _data.currencies[currency.Type] = currency.Amount;

        SaveAsyc().Forget();
    }

    Currency ICurrencyRepository.Load(CurrencyType type)
    {
        return new Currency(type, _data.currencies.GetValueOrDefault(type));
    }

    void IUpgradeRepository.Save(Upgrade upgrade)
    {
        Debug.Log("저장");

        _data.upgradeLevels[upgrade.Type] = upgrade.Level;

        SaveAsyc().Forget();
    }

    Upgrade IUpgradeRepository.Load(UpgradeSpec spec)
    {
        return new Upgrade(spec, _data.upgradeLevels.GetValueOrDefault(spec.Type));
    }
}
