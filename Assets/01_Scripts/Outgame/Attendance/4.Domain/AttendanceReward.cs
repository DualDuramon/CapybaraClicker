using System;
using UnityEngine;

// 출석 한 칸의 기획 값(재화 종류와 양). Inspector에서 넣고 코드에서는 읽기만 한다.
[Serializable]
public class AttendanceReward
{
    [SerializeField] private CurrencyType _currencyType;
    [SerializeField] private double _amount;

    public CurrencyType CurrencyType => throw new NotImplementedException();
    public double Amount => throw new NotImplementedException();

    // 이 칸의 보상을 재화 값으로 바꾼다.
    public Currency ToCurrency()
    {
        throw new NotImplementedException();
    }
}
