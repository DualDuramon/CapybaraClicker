using System;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

// 업그레이드 엔티티가 정해 둔 규칙(비용 공식, 효과 공식, 최대 레벨, 레벨 범위)을 지키는지 확인하는 테스트.
public class UpgradeTests
{
    // 테스트용 기획 값을 만든다. UpgradeSpec은 생성자가 없고 필드가 직렬화 전용이라 JSON으로 채운다.
    private static UpgradeSpec CreateSpec(double baseCost = 100, double costGrowthRate = 1.5, double effectPerLevel = 2, int maxLevel = 5)
    {
        string json = string.Format(
            CultureInfo.InvariantCulture,
            "{{\"_type\":0,\"_name\":\"test\",\"_descriptionFormat\":\"{{0}}\",\"_costCurrencyType\":0,\"_baseCost\":{0},\"_costGrowthRate\":{1},\"_effectPerLevel\":{2},\"_maxLevel\":{3}}}",
            baseCost,
            costGrowthRate,
            effectPerLevel,
            maxLevel);
        return JsonUtility.FromJson<UpgradeSpec>(json);
    }

    [Test]
    public void 레벨_0이면_비용은_기본_비용이다()
    {
        // 준비: 기본 비용 100인 업그레이드를 레벨 0으로 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(baseCost: 100), 0);

        // 실행: 비용을 읽는다.
        Currency cost = upgrade.Cost;

        // 확인: 기본 비용과 같아야 한다.
        Assert.That(cost, Is.EqualTo(new Currency(CurrencyType.Gold, 100)));
    }

    [Test]
    public void 레벨이_하나_오르면_비용에_비용_증가율이_곱해진다()
    {
        // 준비: 기본 비용 100, 증가율 1.5인 업그레이드를 레벨 0으로 만들고 올리기 전 비용을 적어 둔다.
        Upgrade upgrade = new Upgrade(CreateSpec(baseCost: 100, costGrowthRate: 1.5), 0);
        double before = upgrade.Cost.Amount;

        // 실행: 레벨을 하나 올린다.
        upgrade.TryLevelUp();

        // 확인: 비용이 이전 비용 × 1.5여야 한다.
        Assert.That(upgrade.Cost.Amount, Is.EqualTo(before * 1.5).Within(1e-9));
    }

    [Test]
    public void 효과는_레벨당_효과_곱하기_레벨이다()
    {
        // 준비: 레벨당 효과 2인 업그레이드를 레벨 3으로 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(effectPerLevel: 2), 3);

        // 실행: 효과를 읽는다.
        double effect = upgrade.Effect;

        // 확인: 2 × 3 = 6이어야 한다.
        Assert.That(effect, Is.EqualTo(6).Within(1e-9));
    }

    [Test]
    public void 최대_레벨_미만이면_레벨이_하나_오른다()
    {
        // 준비: 최대 레벨 5인 업그레이드를 레벨 4로 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(maxLevel: 5), 4);

        // 실행: 레벨을 올린다.
        upgrade.TryLevelUp();

        // 확인: 레벨이 5여야 한다.
        Assert.That(upgrade.Level, Is.EqualTo(5));
    }

    [Test]
    public void 최대_레벨이면_레벨업은_실패를_알린다()
    {
        // 준비: 최대 레벨 5인 업그레이드를 레벨 5로 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(maxLevel: 5), 5);

        // 실행: 레벨을 올려 본다.
        bool result = upgrade.TryLevelUp();

        // 확인: false여야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 최대_레벨이면_레벨이_오르지_않는다()
    {
        // 준비: 최대 레벨 5인 업그레이드를 레벨 5로 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(maxLevel: 5), 5);

        // 실행: 레벨을 올려 본다.
        upgrade.TryLevelUp();

        // 확인: 레벨이 그대로 5여야 한다.
        Assert.That(upgrade.Level, Is.EqualTo(5));
    }

    [Test]
    public void 레벨이_0보다_작으면_만들_수_없다()
    {
        // 준비: 레벨 -1을 줄 기획 값을 만든다.
        UpgradeSpec spec = CreateSpec();

        // 실행·확인: 만들면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Upgrade(spec, -1));
    }

    [Test]
    public void 레벨이_최대_레벨보다_크면_만들_수_없다()
    {
        // 준비: 최대 레벨 5인 기획 값을 만든다.
        UpgradeSpec spec = CreateSpec(maxLevel: 5);

        // 실행·확인: 레벨 6으로 만들면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Upgrade(spec, 6));
    }

    [Test]
    public void 레벨이_최대_레벨과_같으면_만들_수_있다()
    {
        // 준비: 최대 레벨 5인 기획 값을 만든다.
        UpgradeSpec spec = CreateSpec(maxLevel: 5);

        // 실행: 레벨 5로 만든다.
        Upgrade upgrade = new Upgrade(spec, 5);

        // 확인: 최대 레벨이어야 한다.
        Assert.That(upgrade.IsMaxLevel, Is.True);
    }
}
