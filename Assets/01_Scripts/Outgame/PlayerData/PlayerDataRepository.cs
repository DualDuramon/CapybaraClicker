using System.Collections.Generic;
using UnityEngine;


//흩어져있는 Repository를 하나로 합쳐주기 위함. 이는 네트워크에서 한번에 저장하고 한번에 불러오기 위함
public class PlayerDataRepository : ICurrencyRepository, IUpgradeRepository
{
    private PlayerData _data = new PlayerData();

    void ICurrencyRepository.Save(Currency currency)
    {
        Debug.Log("저장");
        _data.currencies[currency.Type] = currency.Amount;
    }

    Currency ICurrencyRepository.Load(CurrencyType type)
    {
        return new Currency(type, _data.currencies.GetValueOrDefault(type));
    }

    void IUpgradeRepository.Save(Upgrade upgrade)
    {
        Debug.Log("저장");

        _data.upgradeLevels[upgrade.Type] = upgrade.Level;
    }

    Upgrade IUpgradeRepository.Load(UpgradeSpec spec)
    {
        return new Upgrade(spec, _data.upgradeLevels.GetValueOrDefault(spec.Type));
    }
}
