using UnityEngine;

public class GameManager : SingletonBehaviour<GameManager>
{
    [SerializeField] private double _clickPower = 1f;
    [SerializeField] private double _autoClickPower = 1f;

    [SerializeField] private double _gold;
    [SerializeField] private double _gem;

    public double Gold => _gold;
    public double Gem => _gem;

    public double ClickPower => _clickPower;
    public double AutoClickPower => _autoClickPower;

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

    //검증이 끝난 값을 골드에 더한다.
    private void AddGold(double amount)
    {
        _gold += amount;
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

    private void AddGem(double amount)
    {
        _gem += amount;
    }
}