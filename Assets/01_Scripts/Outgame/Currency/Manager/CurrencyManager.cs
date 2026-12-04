using System;
using UnityEngine;

public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    [SerializeField] private double _gold = 0f;
    [SerializeField] private double _gem = 0f;

    public double Gold => _gold;
    public double Gem => _gem;

    //골드나 젬이 바뀌면 알린다. UI는 이 이벤트를 구독하고, 매니저는 UI를 모른다.
    public event Action OnCurrencyChanged;

    //골드를 더한다. 외부에서는 이 메서드로만 골드를 바꿀 수 있다. 0 이하이거나 유한하지 않은 값이면 더하지 않고 false를 돌려준다.
    public bool TryAddGold(double amount)
    {
        if (amount <= 0 || !double.IsFinite(amount))
        {
            return false;
        }

        AddGold(amount);
        return true;
    }

    //검증이 끝난 값을 골드에 더하고 변화를 알린다.
    private void AddGold(double amount)
    {
        _gold += amount;
        OnCurrencyChanged?.Invoke();
    }

    //젬을 더한다. 외부에서는 이 메서드로만 젬을 바꿀 수 있다. 0 이하이거나 유한하지 않은 값이면 더하지 않고 false를 돌려준다.
    public bool TryAddGem(double amount)
    {
        if (amount <= 0 || !double.IsFinite(amount))
        {
            return false;
        }

        AddGem(amount);
        return true;
    }

    //검증이 끝난 값을 젬에 더하고 변화를 알린다.
    private void AddGem(double amount)
    {
        _gem += amount;
        OnCurrencyChanged?.Invoke();
    }
}
