using System;
using NUnit.Framework;

// 재화 값 객체가 정해 둔 규칙(음수 금지, 같은 종류끼리 연산, 0에서 멈춤, 값 비교)을 지키는지 확인하는 테스트.
public class CurrencyTests
{
    [Test]
    public void 음수_금액이면_만들_수_없다()
    {
        // 실행·확인: 금액 -1로 만들면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Currency(CurrencyType.Gold, -1));
    }

    [Test]
    public void 금액이_0이면_만들_수_있다()
    {
        // 실행: 금액 0으로 만든다.
        Currency currency = new Currency(CurrencyType.Gold, 0);

        // 확인: 0인 재화여야 한다.
        Assert.That(currency.IsZero, Is.True);
    }

    [Test]
    public void 같은_종류끼리_더하면_금액이_합쳐진다()
    {
        // 준비: 골드 100과 골드 50을 만든다.
        Currency left = new Currency(CurrencyType.Gold, 100);
        Currency right = new Currency(CurrencyType.Gold, 50);

        // 실행: 더한다.
        Currency result = left + right;

        // 확인: 골드 150이어야 한다.
        Assert.That(result, Is.EqualTo(new Currency(CurrencyType.Gold, 150)));
    }

    [Test]
    public void 같은_종류끼리_빼면_금액이_줄어든다()
    {
        // 준비: 골드 100과 골드 30을 만든다.
        Currency left = new Currency(CurrencyType.Gold, 100);
        Currency right = new Currency(CurrencyType.Gold, 30);

        // 실행: 뺀다.
        Currency result = left - right;

        // 확인: 골드 70이어야 한다.
        Assert.That(result, Is.EqualTo(new Currency(CurrencyType.Gold, 70)));
    }

    [Test]
    public void 빼서_0보다_작아지면_0에서_멈춘다()
    {
        // 준비: 골드 30에서 골드 100을 뺄 준비를 한다.
        Currency left = new Currency(CurrencyType.Gold, 30);
        Currency right = new Currency(CurrencyType.Gold, 100);

        // 실행: 뺀다.
        Currency result = left - right;

        // 확인: 골드 0이어야 한다.
        Assert.That(result, Is.EqualTo(new Currency(CurrencyType.Gold, 0)));
    }

    [Test]
    public void 같은_금액을_빼면_0이_된다()
    {
        // 준비: 골드 100 둘을 만든다.
        Currency left = new Currency(CurrencyType.Gold, 100);
        Currency right = new Currency(CurrencyType.Gold, 100);

        // 실행: 뺀다.
        Currency result = left - right;

        // 확인: 0인 재화여야 한다.
        Assert.That(result.IsZero, Is.True);
    }

    [Test]
    public void 종류가_다르면_더할_수_없다()
    {
        // 준비: 골드와 젬을 만든다.
        Currency gold = new Currency(CurrencyType.Gold, 100);
        Currency gem = new Currency(CurrencyType.Gem, 100);

        // 실행·확인: 더하면 연산 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => _ = gold + gem);
    }

    [Test]
    public void 종류가_다르면_뺄_수_없다()
    {
        // 준비: 골드와 젬을 만든다.
        Currency gold = new Currency(CurrencyType.Gold, 100);
        Currency gem = new Currency(CurrencyType.Gem, 100);

        // 실행·확인: 빼면 연산 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => _ = gold - gem);
    }

    [Test]
    public void 종류와_금액이_같으면_같은_값이다()
    {
        // 준비: 종류와 금액이 같은 골드 100 둘을 따로 만든다.
        Currency left = new Currency(CurrencyType.Gold, 100);
        Currency right = new Currency(CurrencyType.Gold, 100);

        // 실행: 값으로 비교한다.
        bool result = left.Equals(right);

        // 확인: 같아야 한다.
        Assert.That(result, Is.True);
    }

    [Test]
    public void 금액이_다르면_같은_값이_아니다()
    {
        // 준비: 종류는 같고 금액이 다른 둘을 만든다.
        Currency left = new Currency(CurrencyType.Gold, 100);
        Currency right = new Currency(CurrencyType.Gold, 101);

        // 실행: 값으로 비교한다.
        bool result = left.Equals(right);

        // 확인: 달라야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 종류가_다르면_같은_값이_아니다()
    {
        // 준비: 금액은 같고 종류가 다른 둘을 만든다.
        Currency gold = new Currency(CurrencyType.Gold, 100);
        Currency gem = new Currency(CurrencyType.Gem, 100);

        // 실행: 값으로 비교한다.
        bool result = gold.Equals(gem);

        // 확인: 달라야 한다.
        Assert.That(result, Is.False);
    }
}
