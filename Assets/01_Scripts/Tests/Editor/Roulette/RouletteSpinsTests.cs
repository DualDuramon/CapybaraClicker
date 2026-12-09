using System;
using NUnit.Framework;

// 룰렛 사용 기록(RouletteSpins)의 남은 횟수, 판정, 생성자 불변식을 확인하는 테스트.
public class RouletteSpinsTests
{
    private static readonly DateTime Today = new DateTime(2026, 12, 9);

    [Test]
    public void 기록이_없으면_오늘_남은_횟수는_3이다()
    {
        // 준비: 0회, 날짜 없음.
        RouletteSpins spins = new RouletteSpins(0, null);

        // 실행·확인: 남은 횟수가 3이어야 한다.
        Assert.That(spins.GetRemaining(Today), Is.EqualTo(3));
    }

    [Test]
    public void 기록이_없으면_오늘_Spinnable이다()
    {
        // 준비: 0회, 날짜 없음.
        RouletteSpins spins = new RouletteSpins(0, null);

        // 실행·확인: 돌릴 수 있어야 한다.
        Assert.That(spins.GetStatus(Today), Is.EqualTo(RouletteStatus.Spinnable));
    }

    [Test]
    public void 오늘_1회를_썼으면_남은_횟수는_2다()
    {
        // 준비: 오늘 1회.
        RouletteSpins spins = new RouletteSpins(1, Today);

        // 실행·확인: 남은 횟수가 2여야 한다.
        Assert.That(spins.GetRemaining(Today), Is.EqualTo(2));
    }

    [Test]
    public void 오늘_3회를_썼으면_남은_횟수는_0이다()
    {
        // 준비: 오늘 3회.
        RouletteSpins spins = new RouletteSpins(3, Today);

        // 실행·확인: 남은 횟수가 0이어야 한다.
        Assert.That(spins.GetRemaining(Today), Is.EqualTo(0));
    }

    [Test]
    public void 오늘_3회를_썼으면_NoSpinsLeft다()
    {
        // 준비: 오늘 3회.
        RouletteSpins spins = new RouletteSpins(3, Today);

        // 실행·확인: 횟수를 다 썼어야 한다.
        Assert.That(spins.GetStatus(Today), Is.EqualTo(RouletteStatus.NoSpinsLeft));
    }

    [Test]
    public void 어제_3회를_썼으면_오늘_남은_횟수는_3이다()
    {
        // 준비: 어제 3회.
        RouletteSpins spins = new RouletteSpins(3, Today.AddDays(-1));

        // 실행·확인: 오늘은 새로 3회여야 한다.
        Assert.That(spins.GetRemaining(Today), Is.EqualTo(3));
    }

    [Test]
    public void 어제_3회를_썼으면_오늘_Spinnable이다()
    {
        // 준비: 어제 3회.
        RouletteSpins spins = new RouletteSpins(3, Today.AddDays(-1));

        // 실행·확인: 돌릴 수 있어야 한다.
        Assert.That(spins.GetStatus(Today), Is.EqualTo(RouletteStatus.Spinnable));
    }

    [Test]
    public void 어제_1회만_썼어도_오늘_남은_횟수는_3이다()
    {
        // 준비: 어제 1회. 쓰지 않은 2회는 넘어가지 않는다.
        RouletteSpins spins = new RouletteSpins(1, Today.AddDays(-1));

        // 실행·확인: 남은 횟수가 5가 아니라 3이어야 한다.
        Assert.That(spins.GetRemaining(Today), Is.EqualTo(3));
    }

    [Test]
    public void 오늘_23시_59분으로_물어도_오늘_기록으로_본다()
    {
        // 준비: 오늘 2회.
        RouletteSpins spins = new RouletteSpins(2, Today);

        // 실행·확인: 시·분은 보지 않고 날짜만 비교해야 한다.
        Assert.That(spins.GetRemaining(Today.AddHours(23).AddMinutes(59)), Is.EqualTo(1));
    }

    [Test]
    public void 마지막_날짜가_내일이면_남은_횟수는_0이다()
    {
        // 준비: 내일 1회.
        RouletteSpins spins = new RouletteSpins(1, Today.AddDays(1));

        // 실행·확인: 남은 횟수가 0이어야 한다.
        Assert.That(spins.GetRemaining(Today), Is.EqualTo(0));
    }

    [Test]
    public void 마지막_날짜가_내일이면_BlockedFutureDate다()
    {
        // 준비: 내일 1회.
        RouletteSpins spins = new RouletteSpins(1, Today.AddDays(1));

        // 실행·확인: 미래 날짜로 막혀야 한다.
        Assert.That(spins.GetStatus(Today), Is.EqualTo(RouletteStatus.BlockedFutureDate));
    }

    [Test]
    public void 날짜는_시_분을_버리고_저장한다()
    {
        // 준비·실행: 15시 30분이 붙은 날짜로 만든다.
        RouletteSpins spins = new RouletteSpins(1, Today.AddHours(15).AddMinutes(30));

        // 확인: 날짜만 남아야 한다.
        Assert.That(spins.LastSpinDate, Is.EqualTo(Today));
    }

    [Test]
    public void 사용_횟수가_4이면_만들_수_없다()
    {
        // 실행·확인: 범위 밖이라 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new RouletteSpins(4, Today));
    }

    [Test]
    public void 사용_횟수가_마이너스1이면_만들_수_없다()
    {
        // 실행·확인: 범위 밖이라 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new RouletteSpins(-1, Today));
    }

    [Test]
    public void _0회인데_날짜가_있으면_만들_수_없다()
    {
        // 실행·확인: 앞뒤가 맞지 않아 예외가 나야 한다.
        Assert.Throws<ArgumentException>(() => new RouletteSpins(0, Today));
    }

    [Test]
    public void _1회인데_날짜가_없으면_만들_수_없다()
    {
        // 실행·확인: 앞뒤가 맞지 않아 예외가 나야 한다.
        Assert.Throws<ArgumentException>(() => new RouletteSpins(1, null));
    }
}
