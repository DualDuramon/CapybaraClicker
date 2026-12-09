using System;
using NUnit.Framework;

// 룰렛 사용 기록의 TryConsume이 횟수를 올리고 날짜를 바꾸며, 돌릴 수 없을 때는 아무것도 바꾸지 않는지 확인하는 테스트.
public class RouletteSpinsConsumeTests
{
    private static readonly DateTime Today = new DateTime(2026, 12, 9);

    [Test]
    public void 오늘_0회에서_세_번_TryConsume하면_모두_true이고_남은_횟수는_2_1_0이다()
    {
        // 준비: 기록 없음.
        RouletteSpins spins = new RouletteSpins(0, null);

        // 실행·확인: 세 번 연달아 돌린다.
        Assert.That(spins.TryConsume(Today), Is.True);
        Assert.That(spins.GetRemaining(Today), Is.EqualTo(2));
        Assert.That(spins.TryConsume(Today), Is.True);
        Assert.That(spins.GetRemaining(Today), Is.EqualTo(1));
        Assert.That(spins.TryConsume(Today), Is.True);
        Assert.That(spins.GetRemaining(Today), Is.EqualTo(0));
    }

    [Test]
    public void 성공하면_마지막_날짜가_오늘이_된다()
    {
        // 준비: 기록 없음.
        RouletteSpins spins = new RouletteSpins(0, null);

        // 실행: 오늘 15시 30분으로 돌린다.
        spins.TryConsume(Today.AddHours(15).AddMinutes(30));

        // 확인: 시·분 없는 오늘 날짜여야 한다.
        Assert.That(spins.LastSpinDate, Is.EqualTo(Today));
        Assert.That(spins.UsedCount, Is.EqualTo(1));
    }

    [Test]
    public void 오늘_3회를_썼으면_TryConsume은_false이고_횟수와_날짜가_그대로다()
    {
        // 준비: 오늘 3회.
        RouletteSpins spins = new RouletteSpins(3, Today);

        // 실행: 한 번 더 돌린다.
        bool result = spins.TryConsume(Today);

        // 확인: 실패하고 아무것도 바뀌지 않아야 한다.
        Assert.That(result, Is.False);
        Assert.That(spins.UsedCount, Is.EqualTo(3));
        Assert.That(spins.LastSpinDate, Is.EqualTo(Today));
    }

    [Test]
    public void 어제_3회를_썼으면_오늘_TryConsume은_true이고_남은_횟수는_2다()
    {
        // 준비: 어제 3회.
        RouletteSpins spins = new RouletteSpins(3, Today.AddDays(-1));

        // 실행: 오늘 돌린다.
        bool result = spins.TryConsume(Today);

        // 확인: 성공하고 오늘 1회를 쓴 상태여야 한다.
        Assert.That(result, Is.True);
        Assert.That(spins.UsedCount, Is.EqualTo(1));
        Assert.That(spins.GetRemaining(Today), Is.EqualTo(2));
        Assert.That(spins.LastSpinDate, Is.EqualTo(Today));
    }

    [Test]
    public void 마지막_날짜가_미래면_TryConsume은_false이고_아무것도_바뀌지_않는다()
    {
        // 준비: 내일 1회.
        RouletteSpins spins = new RouletteSpins(1, Today.AddDays(1));

        // 실행: 오늘 돌린다.
        bool result = spins.TryConsume(Today);

        // 확인: 실패하고 아무것도 바뀌지 않아야 한다.
        Assert.That(result, Is.False);
        Assert.That(spins.UsedCount, Is.EqualTo(1));
        Assert.That(spins.LastSpinDate, Is.EqualTo(Today.AddDays(1)));
    }

    [Test]
    public void 어제_23시_59분에_3회째를_썼으면_오늘_날짜로_남은_횟수는_3이다()
    {
        // 준비: 어제 23시 59분에 3회째를 쓴 기록. 누른 시점의 날짜로 기록된다.
        RouletteSpins spins = new RouletteSpins(2, Today.AddDays(-1));
        spins.TryConsume(Today.AddMinutes(-1));

        // 실행·확인: 오늘 날짜로 물으면 3이어야 한다.
        Assert.That(spins.UsedCount, Is.EqualTo(3));
        Assert.That(spins.GetRemaining(Today), Is.EqualTo(3));
    }
}
