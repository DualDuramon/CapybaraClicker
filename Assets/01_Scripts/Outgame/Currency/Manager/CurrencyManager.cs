using System;

public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    //매니저의 역할은 재화 데이터들을 관리(BREAD = Brows, Read, Edit, Add, Delete 를 지키기)

    private readonly double[] _balances = new double[(int)CurrencyType.Length];

    public double Get(CurrencyType type) => _balances[(int)type];

    //골드나 젬이 바뀌면 알린다. UI는 이 이벤트를 구독하고, 매니저는 UI를 모른다.
    public event Action OnCurrencyChanged;


    //재화 추가 범용 함수
    public bool TryAddCurrency(CurrencyType type, double amount)
    {
        if (amount < 0) return false;

        _balances[(int)type] += amount;
        return true;
    }

}
