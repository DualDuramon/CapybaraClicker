using System;
using System.Reflection;
using NUnit.Framework;

// 출석 한 칸의 기획 값(AttendanceReward)이 재화 값으로 바뀌는 규칙을 확인하는 테스트.
public class AttendanceRewardTests
{
    // 테스트용 보상 한 칸을 만든다. 필드가 직렬화 전용이고 JSON은 NaN·무한대를 담지 못해 리플렉션으로 채운다.
    internal static AttendanceReward CreateReward(CurrencyType type, double amount)
    {
        AttendanceReward reward = new AttendanceReward();
        BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(AttendanceReward).GetField("_currencyType", flags).SetValue(reward, type);
        typeof(AttendanceReward).GetField("_amount", flags).SetValue(reward, amount);
        return reward;
    }

    [Test]
    public void 젬_10이면_new_Currency_CurrencyType_Gem_10_과_같다()
    {
        // 준비: 젬 10인 보상을 만든다.
        AttendanceReward reward = CreateReward(CurrencyType.Gem, 10);

        // 실행: 재화 값으로 바꾼다.
        Currency currency = reward.ToCurrency();

        // 확인: 젬 10이어야 한다.
        Assert.That(currency, Is.EqualTo(new Currency(CurrencyType.Gem, 10)));
    }

    [Test]
    public void 골드_100이면_new_Currency_CurrencyType_Gold_100_과_같다()
    {
        // 준비: 골드 100인 보상을 만든다.
        AttendanceReward reward = CreateReward(CurrencyType.Gold, 100);

        // 실행: 재화 값으로 바꾼다.
        Currency currency = reward.ToCurrency();

        // 확인: 골드 100이어야 한다.
        Assert.That(currency, Is.EqualTo(new Currency(CurrencyType.Gold, 100)));
    }

    [Test]
    public void 골드_0이면_new_Currency_CurrencyType_Gold_0_이다()
    {
        // 준비: 골드 0인 보상을 만든다. 0을 막는 것은 테이블 검사의 일이다.
        AttendanceReward reward = CreateReward(CurrencyType.Gold, 0);

        // 실행: 재화 값으로 바꾼다.
        Currency currency = reward.ToCurrency();

        // 확인: 골드 0이어야 한다.
        Assert.That(currency, Is.EqualTo(new Currency(CurrencyType.Gold, 0)));
    }

    [Test]
    public void 재화_종류가_CurrencyType_Length이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 재화 종류가 개수용 Length인 보상을 만든다.
        AttendanceReward reward = CreateReward(CurrencyType.Length, 10);

        // 실행·확인: 재화 값으로 바꾸면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => reward.ToCurrency());
    }

    [Test]
    public void 재화_종류가_CurrencyType_99이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 재화 종류가 정의되지 않은 값 99인 보상을 만든다.
        AttendanceReward reward = CreateReward((CurrencyType)99, 10);

        // 실행·확인: 재화 값으로 바꾸면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => reward.ToCurrency());
    }

    [Test]
    public void 양이_마이너스1이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 양이 -1인 보상을 만든다.
        AttendanceReward reward = CreateReward(CurrencyType.Gold, -1);

        // 실행·확인: 재화 값으로 바꾸면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => reward.ToCurrency());
    }

    [Test]
    public void 양이_double_NaN이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 양이 NaN인 보상을 만든다.
        AttendanceReward reward = CreateReward(CurrencyType.Gold, double.NaN);

        // 실행·확인: 재화 값으로 바꾸면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => reward.ToCurrency());
    }

    [Test]
    public void 양이_double_PositiveInfinity이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 양이 양의 무한대인 보상을 만든다.
        AttendanceReward reward = CreateReward(CurrencyType.Gold, double.PositiveInfinity);

        // 실행·확인: 재화 값으로 바꾸면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => reward.ToCurrency());
    }
}
