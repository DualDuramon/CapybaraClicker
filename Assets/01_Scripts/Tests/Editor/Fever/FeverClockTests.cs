using System;
using System.Reflection;
using NUnit.Framework;

// 백그라운드 시간을 제외한 피버 시각을 검사한다.
public class FeverClockTests
{
    private static FeverClock Clock(double pausedSeconds = 0, double? pausedAtSeconds = null)
    {
        var clock = new FeverClock();
        typeof(FeverClock).GetField("_pausedSeconds", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(clock, pausedSeconds);
        typeof(FeverClock).GetField("_pausedAtSeconds", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(clock, pausedAtSeconds);
        return clock;
    }

    private static FeverState ActiveState()
    {
        var state = new FeverState(30, 10, 2);
        for (int i = 0; i < 30; i++) state.TryApplyHit(ClickType.Manual, 100, out _);
        state.TryAdvance(104);
        return state;
    }

    [Test]
    public void 일시정지와_복귀를_거쳐_남은_시간을_유지하고_만료한다()
    {
        // 준비: 100초에 피버를 발동하고 4초 동안 진행한다.
        var clock = new FeverClock();
        var state = new FeverState(30, 10, 2);
        for (int i = 0; i < 30; i++) state.TryApplyHit(ClickType.Manual, clock.GetPlayTimeSeconds(100), out _);
        state.TryAdvance(clock.GetPlayTimeSeconds(104));

        // 실행: 20초 동안 백그라운드에 있다가 복귀한다.
        Assert.That(clock.TrySetPaused(true, 104), Is.True);
        Assert.That(clock.TrySetPaused(false, 124), Is.True);
        state.TryAdvance(clock.GetPlayTimeSeconds(124));

        // 확인: 복귀 직후 6초가 남고 그 후 6초가 지나면 종료된다.
        Assert.That(state.IsActive, Is.True);
        Assert.That(state.RemainingSeconds, Is.EqualTo(6));
        Assert.That(state.GaugeRatio, Is.EqualTo(0.6).Within(1e-9));
        state.TryAdvance(clock.GetPlayTimeSeconds(130));
        Assert.That(state.IsActive, Is.False);
        Assert.That(state.GaugeRatio, Is.Zero);
    }

    [Test]
    public void 일시정지가_없으면_원시_시각이_플레이_시각이다()
    {
        // 준비: 일시정지하지 않은 시계를 만든다.
        var clock = Clock();
        // 실행과 확인: 원시 시각이 그대로 반환된다.
        Assert.That(clock.GetPlayTimeSeconds(104), Is.EqualTo(104));
    }

    [Test]
    public void 백그라운드에_들어가면_true다()
    {
        // 준비: 실행 중인 시계를 만든다.
        var clock = Clock();
        // 실행과 확인: 일시정지가 반영된다.
        Assert.That(clock.TrySetPaused(true, 104), Is.True);
    }

    [Test]
    public void 백그라운드에서는_플레이_시각이_유지된다()
    {
        // 준비: 104초에 일시정지한 시계를 만든다.
        var clock = Clock(pausedAtSeconds: 104);
        // 실행과 확인: 일시정지 시작 시각을 반환한다.
        Assert.That(clock.GetPlayTimeSeconds(114), Is.EqualTo(104));
    }

    [Test]
    public void 백그라운드에서_복귀하면_true다()
    {
        // 준비: 104초에 일시정지한 시계를 만든다.
        var clock = Clock(pausedAtSeconds: 104);
        // 실행과 확인: 복귀가 반영된다.
        Assert.That(clock.TrySetPaused(false, 124), Is.True);
    }

    [Test]
    public void 복귀_직후_플레이_시각은_정지한_시각이다()
    {
        // 준비: 20초를 제외한 시계를 만든다.
        var clock = Clock(pausedSeconds: 20);
        // 실행과 확인: 복귀 직후 시각을 확인한다.
        Assert.That(clock.GetPlayTimeSeconds(124), Is.EqualTo(104));
    }

    [Test]
    public void 복귀_직후_남은_피버는_6초다()
    {
        // 준비: 4초 진행한 피버와 복귀한 시계를 만든다.
        var state = ActiveState(); var clock = Clock(pausedSeconds: 20);
        // 실행: 보정된 복귀 시각을 적용한다.
        state.TryAdvance(clock.GetPlayTimeSeconds(124));
        // 확인: 남은 시간은 6초다.
        Assert.That(state.RemainingSeconds, Is.EqualTo(6));
    }

    [Test]
    public void 복귀_직후_게이지는_60퍼센트다()
    {
        // 준비: 4초 진행한 피버와 복귀한 시계를 만든다.
        var state = ActiveState(); var clock = Clock(pausedSeconds: 20);
        // 실행: 보정된 복귀 시각을 적용한다.
        state.TryAdvance(clock.GetPlayTimeSeconds(124));
        // 확인: 게이지 비율은 0.6이다.
        Assert.That(state.GaugeRatio, Is.EqualTo(0.6).Within(1e-9));
    }

    [Test]
    public void 복귀_후_6초가_지나면_피버가_종료된다()
    {
        // 준비: 4초 진행한 피버와 복귀한 시계를 만든다.
        var state = ActiveState(); var clock = Clock(pausedSeconds: 20);
        // 실행: 복귀 후 6초가 지난 시각을 적용한다.
        state.TryAdvance(clock.GetPlayTimeSeconds(130));
        // 확인: 피버가 종료된다.
        Assert.That(state.IsActive, Is.False);
    }

    [Test]
    public void 복귀_후_6초가_지나면_게이지는_0이다()
    {
        // 준비: 4초 진행한 피버와 복귀한 시계를 만든다.
        var state = ActiveState(); var clock = Clock(pausedSeconds: 20);
        // 실행: 복귀 후 6초가 지난 시각을 적용한다.
        state.TryAdvance(clock.GetPlayTimeSeconds(130));
        // 확인: 게이지가 비어 있다.
        Assert.That(state.GaugeRatio, Is.Zero);
    }

    [Test]
    public void 두_구간을_제외하면_플레이_시각은_107초다()
    {
        // 준비: 두 구간 총 23초를 제외한 시계를 만든다.
        var clock = Clock(pausedSeconds: 23);
        // 실행과 확인: 보정된 시각을 확인한다.
        Assert.That(clock.GetPlayTimeSeconds(130), Is.EqualTo(107));
    }

    [Test]
    public void 잘못된_원시_시각_조회는_예외다()
    {
        // 준비: 시계와 유효하지 않은 값을 준비한다.
        var clock = Clock();
        // 실행과 확인: 각 잘못된 입력을 거부한다.
        foreach (double value in new[] { -1d, double.NaN }) Assert.Throws<ArgumentOutOfRangeException>(() => clock.GetPlayTimeSeconds(value));
    }

    [Test]
    public void 잘못된_원시_시각_일시정지는_예외다()
    {
        // 준비: 시계와 유효하지 않은 값을 준비한다.
        var clock = Clock();
        // 실행과 확인: 각 잘못된 입력을 거부한다.
        foreach (double value in new[] { -1d, double.PositiveInfinity }) Assert.Throws<ArgumentOutOfRangeException>(() => clock.TrySetPaused(true, value));
    }

    [Test]
    public void 중복_일시정지는_false이고_시작점이_유지된다()
    {
        // 준비: 104초에 일시정지한 시계를 만든다.
        var clock = Clock(pausedAtSeconds: 104);
        // 실행: 중복 일시정지를 전달한다.
        bool changed = clock.TrySetPaused(true, 110);
        // 확인: 변경되지 않고 시작점을 보존한다.
        Assert.That((changed, typeof(FeverClock).GetField("_pausedAtSeconds", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(clock)), Is.EqualTo((false, (object)104d)));
    }

    [Test]
    public void 중복_복귀는_false이고_제외_시간이_유지된다()
    {
        // 준비: 20초를 제외하고 복귀한 시계를 만든다.
        var clock = Clock(pausedSeconds: 20);
        // 실행: 중복 복귀를 전달한다.
        bool changed = clock.TrySetPaused(false, 126);
        // 확인: 변경되지 않고 제외 시간을 보존한다.
        Assert.That((changed, typeof(FeverClock).GetField("_pausedSeconds", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(clock)), Is.EqualTo((false, (object)20d)));
    }
}
