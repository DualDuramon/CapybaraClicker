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

    // 서버에서 받은 DTO 한 줄을 기획 값으로 바꾼다. 종류 이름과 빈 값만 검사하고, 숫자 범위는 Upgrade 생성자가 검사한다.
    public static UpgradeSpec FromDto(UpgradeSpecDTO dto)
    {
        // DTO가 없으면 바꿀 수 없다.
        if (dto == null)
        {
            throw new FormatException("업그레이드 기획 값 한 줄이 비어 있습니다.");
        }

        // 문자열로 온 업그레이드 종류와 재화 종류를 enum으로 바꾼다.
        UpgradeType type = ParseEnum(dto.type, UpgradeType.Length, "업그레이드 종류");
        CurrencyType costCurrencyType = ParseEnum(dto.cost_currency_type, CurrencyType.Length, $"[{type}] 비용 재화 종류");

        // 화면에 쓰는 이름과 설명 형식은 비어 있으면 안 된다.
        if (string.IsNullOrEmpty(dto.name) || string.IsNullOrEmpty(dto.description_format))
        {
            throw new FormatException($"[{type}] 이름과 설명 형식은 비어 있으면 안 됩니다.");
        }

        // 검사를 통과한 값으로 기획 값을 채운다.
        return new UpgradeSpec
        {
            _type = type,
            _name = dto.name,
            _descriptionFormat = dto.description_format,
            _costCurrencyType = costCurrencyType,
            _baseCost = dto.base_cost,
            _costGrowthRate = dto.cost_growth_rate,
            _effectPerLevel = dto.effect_per_level,
            _maxLevel = dto.max_level,
        };
    }

    // enum 이름과 대소문자까지 똑같은 문자열만 받는다. "3" 같은 숫자 문자열과 개수용 Length는 종류가 아니므로 막는다.
    private static T ParseEnum<T>(string value, T length, string fieldName) where T : struct, Enum
    {
        // 이름으로 바꿀 수 있고, 숫자가 아닌 이름 그대로이며, Length가 아니어야 한다.
        if (!Enum.TryParse(value, false, out T parsed) ||
            parsed.ToString() != value ||
            parsed.Equals(length))
        {
            throw new FormatException($"{fieldName}가 올바르지 않습니다: \"{value}\"");
        }

        return parsed;
    }
}

// 업그레이드 기획 값 한 줄. 서버 JSON(upgrade_specs 테이블의 한 행)을 그대로 옮겨 담는 직렬화 형식이다.
// JsonUtility는 필드 이름이 JSON 키와 대소문자까지 같아야 읽으므로 서버 키(snake_case) 그대로 public 필드로 둔다.
// JsonUtility는 문자열을 enum으로 바꾸지 못하므로 type과 cost_currency_type은 string으로 받고, UpgradeSpec으로 바꿀 때 검증한다.
[Serializable]
public class UpgradeSpecDTO
{
    public string type;
    public string name;
    public string description_format;
    public string cost_currency_type;
    public double base_cost;
    public double cost_growth_rate;
    public double effect_per_level;
    public int max_level;
}