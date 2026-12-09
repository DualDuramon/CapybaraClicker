using System;
using UnityEngine;

// 룰렛 한 칸의 기획 값(재화 종류, 수량, 가중치). 수량은 0(꽝)과 음수(벌칙)를 허용해서 Currency로 담지 않는다. Inspector에서 넣고 코드에서는 읽기만 한다.
[Serializable]
public class RouletteSlot
{
    [SerializeField] private CurrencyType _currencyType = CurrencyType.Gem;
    [SerializeField] private double _amount;
    [SerializeField] private double _weight;

    // 데이터가 모자라 채운 빈 칸인지. Inspector에는 보이지 않는다.
    [NonSerialized] private bool _isEmpty;

    public CurrencyType CurrencyType => _currencyType;
    public double Amount => _amount;
    public double Weight => _weight;
    public bool IsEmpty => _isEmpty;

    // Unity 직렬화와 Inspector의 새 항목에 쓰는 기본 생성자.
    public RouletteSlot()
    {
    }

    // 종류, 수량, 가중치로 칸을 만든다.
    public RouletteSlot(CurrencyType currencyType, double amount, double weight)
    {
        _currencyType = currencyType;
        _amount = amount;
        _weight = weight;
    }

    // 수량 표시가 없고 당첨되지 않는 빈 칸을 만든다.
    public static RouletteSlot CreateEmpty()
    {
        // 가중치 0인 칸에 빈 칸 표시를 붙인다.
        RouletteSlot slot = new RouletteSlot(CurrencyType.Gem, 0, 0);
        slot._isEmpty = true;
        return slot;
    }
}
