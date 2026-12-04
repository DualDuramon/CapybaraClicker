using System;

// 업그레이드 엔티티. 기획 값(UpgradeSpec) 하나와 지금 레벨을 들고 있고, 종류(Type)가 같으면 같은 업그레이드로 본다.
public class Upgrade : IReadOnlyUpgrade, IEquatable<Upgrade>
{
    private readonly UpgradeSpec _spec;
    private int _level;

    public UpgradeSpec Spec => _spec;
    public UpgradeType Type => _spec.Type;
    public int Level => _level;

    // 최대 레벨에 도달했는지 알려 준다.
    public bool IsMaxLevel => _level >= _spec.MaxLevel;

    // 지금 레벨의 비용. 기본 비용 × 비용 증가율^레벨.
    public Currency Cost => new Currency(_spec.CostCurrencyType, _spec.BaseCost * Math.Pow(_spec.CostGrowthRate, _level));

    // 지금 레벨의 효과. 레벨당 효과 × 레벨.
    public double Effect => _spec.EffectPerLevel * _level;

    public Upgrade(UpgradeSpec spec, int level = 0)
    {
        // 기획 값이 없으면 만들 수 없다.
        if (spec == null)
        {
            throw new ArgumentNullException(nameof(spec), "업그레이드 기획 값이 없습니다.");
        }

        // 기획 값이 말이 되는지 확인한다. NaN과 무한대도 걸러지도록 "맞는 경우"를 기준으로 검사한다.
        if (!(spec.BaseCost > 0) || !double.IsFinite(spec.BaseCost))
        {
            throw new ArgumentOutOfRangeException(nameof(spec), spec.BaseCost, $"[{spec.Type}] 기본 비용은 0보다 큰 유한한 수여야 합니다.");
        }

        if (!(spec.CostGrowthRate > 1) || !double.IsFinite(spec.CostGrowthRate))
        {
            throw new ArgumentOutOfRangeException(nameof(spec), spec.CostGrowthRate, $"[{spec.Type}] 비용 증가율은 1보다 큰 유한한 수여야 합니다.");
        }

        if (!(spec.EffectPerLevel > 0) || !double.IsFinite(spec.EffectPerLevel))
        {
            throw new ArgumentOutOfRangeException(nameof(spec), spec.EffectPerLevel, $"[{spec.Type}] 레벨당 효과는 0보다 큰 유한한 수여야 합니다.");
        }

        if (spec.MaxLevel <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(spec), spec.MaxLevel, $"[{spec.Type}] 최대 레벨은 0보다 커야 합니다.");
        }

        // 레벨은 0부터 최대 레벨까지만 허용한다.
        if (level < 0 || level > spec.MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"[{spec.Type}] 레벨은 0부터 최대 레벨({spec.MaxLevel})까지여야 합니다.");
        }

        _spec = spec;
        _level = level;
    }

    // 레벨을 하나 올린다. 최대 레벨이면 올리지 않고 false를 돌려준다. 재화를 빼는 일은 하지 않는다.
    public bool TryLevelUp()
    {
        // 최대 레벨이면 더 올릴 수 없다.
        if (IsMaxLevel)
        {
            return false;
        }

        // 레벨을 하나 올린다.
        _level++;
        return true;
    }

    // 종류가 같으면 같은 업그레이드다.
    public bool Equals(Upgrade other) => other != null && Type == other.Type;

    public override bool Equals(object obj) => Equals(obj as Upgrade);

    public override int GetHashCode() => Type.GetHashCode();
}
