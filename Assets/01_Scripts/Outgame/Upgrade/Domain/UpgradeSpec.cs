using System;
using UnityEngine;

// 업그레이드 한 줄의 기획 값. Inspector에서 넣고 코드에서는 읽기만 하며, 레벨처럼 플레이 중 바뀌는 값은 담지 않는다.
[Serializable]
public class UpgradeSpec
{
    [SerializeField] private UpgradeType _type;
    [SerializeField] private string _name;
    // 설명 형식은 {0} 자리에 레벨당 효과 같은 값을 넣어 쓰는 문자열이다. (예: "클릭 파워 +{0}")
    [SerializeField] private string _descriptionFormat;
    [SerializeField] private CurrencyType _costCurrencyType;
    [SerializeField] private double _baseCost;
    [SerializeField] private double _costGrowthRate;
    [SerializeField] private double _effectPerLevel;
    [SerializeField] private int _maxLevel;

    public UpgradeType Type => _type;
    public string Name => _name;
    public string DescriptionFormat => _descriptionFormat;
    public CurrencyType CostCurrencyType => _costCurrencyType;
    public double BaseCost => _baseCost;
    public double CostGrowthRate => _costGrowthRate;
    public double EffectPerLevel => _effectPerLevel;
    public int MaxLevel => _maxLevel;
}
