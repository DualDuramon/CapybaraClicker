using System;
using UnityEngine;

// 출석 한 칸의 기획 값(재화 종류와 양). Inspector에서 넣고 코드에서는 읽기만 한다.
[Serializable]
public class AttendanceReward
{
    [SerializeField] private CurrencyType _currencyType;
    [SerializeField] private double _amount;

    public CurrencyType CurrencyType => _currencyType;
    public double Amount => _amount;

    // 이 칸의 보상을 재화 값으로 바꾼다.
    public Currency ToCurrency()
    {
        // 종류와 양을 재화 값 하나로 묶는다. 잘못된 종류나 양은 Currency 생성자가 막는다.
        return new Currency(_currencyType, _amount);
    }
}
