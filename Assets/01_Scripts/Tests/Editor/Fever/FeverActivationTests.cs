using System;
using System.Reflection;
using System.Runtime.Serialization;
using NUnit.Framework;

// 피버 발동과 만료의 시간 경계를 검사한다.
public class FeverActivationTests
{
    private static FeverState Charged(int hits = 29)
    {
        var state = (FeverState)FormatterServices.GetUninitializedObject(typeof(FeverState));
        Set(state, "_requiredHits", 30);
        Set(state, "_chargedHits", hits);
        Set(state, "_durationSeconds", 10d);
        Set(state, "_damageMultiplier", 2d);
        return state;
    }

    private static FeverState Active()
    {
        var state = Charged(30);
        Set(state, "_endsAtSeconds", (double?)110d);
        Set(state, "_remainingSeconds", 10d);
        return state;
    }

    private static void Set(FeverState state, string name, object value)
    {
        typeof(FeverState).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(state, value);
    }

    private sealed class View : IReadOnlyFeverState
    {
        public View(bool active, double ratio) { IsActive = active; GaugeRatio = ratio; }
        public int ChargedHits => 0;
        public double ChargeRatio => GaugeRatio;
        public bool IsActive { get; }
        public double RemainingSeconds => 0;
        public double GaugeRatio { get; }
    }

    [Test]
    public void ConstructorStartsInactive()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Assert.That(new FeverState(30, 10, 2).IsActive, Is.False);
    }

    [Test]
    public void ThresholdChangesState()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Assert.That(Charged().TryApplyHit(ClickType.Manual, 100, out _), Is.True);
    }

    [Test]
    public void ThresholdActivates()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var state = Charged(); state.TryApplyHit(ClickType.Manual, 100, out _); Assert.That(state.IsActive, Is.True);
    }

    [Test]
    public void ThresholdHasFullDuration()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var state = Charged(); state.TryApplyHit(ClickType.Manual, 100, out _); Assert.That(state.RemainingSeconds, Is.EqualTo(10));
    }

    [Test]
    public void ThresholdHitDoubles()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Charged().TryApplyHit(ClickType.Manual, 100, out double multiplier); Assert.That(multiplier, Is.EqualTo(2));
    }

    [Test]
    public void ActiveManualDoubles()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Active().TryApplyHit(ClickType.Manual, 103, out double multiplier); Assert.That(multiplier, Is.EqualTo(2));
    }

    [Test]
    public void ActiveAutoDoubles()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Active().TryApplyHit(ClickType.Auto, 103, out double multiplier); Assert.That(multiplier, Is.EqualTo(2));
    }

    [Test]
    public void ActiveHitsDoNotCharge()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var state = Active(); int before = state.ChargedHits; state.TryApplyHit(ClickType.Manual, 103, out _); state.TryApplyHit(ClickType.Auto, 103, out _); Assert.That(state.ChargedHits, Is.EqualTo(before));
    }

    [Test]
    public void HitsDoNotExtendExpiry()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var state = Active(); state.TryApplyHit(ClickType.Manual, 103, out _); state.TryApplyHit(ClickType.Auto, 103, out _); state.TryAdvance(105); Assert.That(state.RemainingSeconds, Is.EqualTo(5));
    }

    [Test]
    public void AdvanceReportsChange()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Assert.That(Active().TryAdvance(105), Is.True);
    }

    [Test]
    public void HalfDurationRatio()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var state = Active(); state.TryAdvance(105); Assert.That(state.GaugeRatio, Is.EqualTo(0.5).Within(1e-9));
    }

    [Test]
    public void ChargingPercentFloors()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Assert.That(UI_FeverGauge.GetDisplayPercent(new View(false, 29.0 / 30)), Is.EqualTo(96));
    }

    [Test]
    public void ActiveHalfPercent()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Assert.That(UI_FeverGauge.GetDisplayPercent(new View(true, 0.5)), Is.EqualTo(50));
    }

    [Test]
    public void ActivationRatioFull()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var state = Charged(); state.TryApplyHit(ClickType.Manual, 100, out _); Assert.That(state.GaugeRatio, Is.EqualTo(1));
    }

    [Test]
    public void ActivationPercentFull()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Assert.That(UI_FeverGauge.GetDisplayPercent(new View(true, 1)), Is.EqualTo(100));
    }

    [Test]
    public void SmallRemainderRoundsUp()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Assert.That(UI_FeverGauge.GetDisplayPercent(new View(true, 0.05 / 10)), Is.EqualTo(1));
    }

    [Test]
    public void SameTimeUnchanged()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Assert.That(Active().TryAdvance(100), Is.False);
    }

    [Test]
    public void ExpiryResetsGauge()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var state = Active(); state.TryAdvance(110); Assert.That(state.GaugeRatio, Is.Zero);
    }

    [Test]
    public void AutoAtExpiryEnds()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var state = Active(); state.TryApplyHit(ClickType.Auto, 110, out _); Assert.That(state.IsActive, Is.False);
    }

    [Test]
    public void AutoAtExpiryClearsCharge()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var state = Active(); state.TryApplyHit(ClickType.Auto, 110, out _); Assert.That(state.ChargedHits, Is.Zero);
    }

    [Test]
    public void HitsAtExpiryUseBaseMultiplier()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var a = Active(); a.TryApplyHit(ClickType.Auto, 110, out double x); var b = Active(); b.TryApplyHit(ClickType.Manual, 110, out double y); Assert.That(new[] { x, y }, Is.All.EqualTo(1));
    }

    [Test]
    public void ManualAtExpiryStartsCharge()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var state = Active(); state.TryApplyHit(ClickType.Manual, 110, out _); Assert.That(state.ChargedHits, Is.EqualTo(1));
    }

    [Test]
    public void InvalidCountThrows()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new FeverState(0, 10, 2));
    }

    [Test]
    public void InvalidDurationThrows()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        foreach (double value in new[] { 0d, double.NaN }) Assert.Throws<ArgumentOutOfRangeException>(() => new FeverState(30, value, 2));
    }

    [Test]
    public void InvalidMultiplierThrows()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        foreach (double value in new[] { 1d, double.PositiveInfinity }) Assert.Throws<ArgumentOutOfRangeException>(() => new FeverState(30, 10, value));
    }

    [Test]
    public void InvalidAdvanceTimeThrows()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        foreach (double value in new[] { -1d, double.NaN }) Assert.Throws<ArgumentOutOfRangeException>(() => Charged().TryAdvance(value));
    }

    [Test]
    public void InvalidHitTimeThrows()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        foreach (double value in new[] { -1d, double.PositiveInfinity }) Assert.Throws<ArgumentOutOfRangeException>(() => Charged().TryApplyHit(ClickType.Manual, value, out _));
    }

    [Test]
    public void UnknownHitUsesBaseMultiplier()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Active().TryApplyHit((ClickType)99, 101, out double multiplier); Assert.That(multiplier, Is.EqualTo(1));
    }

    [Test]
    public void UnknownHitDoesNotCharge()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        var state = Charged(1); state.TryApplyHit((ClickType)99, 1, out _); Assert.That(state.ChargedHits, Is.EqualTo(1));
    }

    [Test]
    public void NullStatePercentZero()
    {
        // 준비와 실행: 조건에 맞는 상태에서 동작을 확인한다.
        Assert.That(UI_FeverGauge.GetDisplayPercent(null), Is.Zero);
    }
}

