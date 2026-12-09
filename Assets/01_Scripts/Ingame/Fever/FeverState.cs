using System;

// 직접 타격과 경과 시간으로 피버 발동과 만료를 판정한다.
public sealed class FeverState : IReadOnlyFeverState
{
    private readonly int _requiredHits;
    private int _chargedHits;
    private readonly double _durationSeconds;
    private readonly double _damageMultiplier;
    private double? _endsAtSeconds;
    private double _remainingSeconds;

    public FeverState(int requiredHits) : this(requiredHits, 10, 2)
    {
    }

    public FeverState(int requiredHits, double durationSeconds, double damageMultiplier)
    {
        // 기획 값의 유효 범위를 검사한다.
        if (requiredHits <= 0) throw new ArgumentOutOfRangeException(nameof(requiredHits));
        if (!(durationSeconds > 0) || double.IsInfinity(durationSeconds)) throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        if (!(damageMultiplier > 1) || double.IsInfinity(damageMultiplier)) throw new ArgumentOutOfRangeException(nameof(damageMultiplier));
        _requiredHits = requiredHits;
        _durationSeconds = durationSeconds;
        _damageMultiplier = damageMultiplier;
    }

    public int ChargedHits => _chargedHits;
    public double ChargeRatio => (double)_chargedHits / _requiredHits;
    public bool IsActive => _endsAtSeconds.HasValue;
    public double RemainingSeconds => _remainingSeconds;
    public double GaugeRatio => IsActive ? _remainingSeconds / _durationSeconds : ChargeRatio;

    public bool TryCharge(ClickType clickType)
    {
        // 기존 충전 API는 발동 직전까지 충전한다.
        if (clickType != ClickType.Manual || _chargedHits >= _requiredHits - 1) return false;
        _chargedHits++;
        return true;
    }

    public bool TryAdvance(double playTimeSeconds)
    {
        // 시각을 검사하고 진행 중인 피버의 남은 시간을 갱신한다.
        if (!(playTimeSeconds >= 0) || double.IsInfinity(playTimeSeconds)) throw new ArgumentOutOfRangeException(nameof(playTimeSeconds));
        if (!IsActive) return false;
        double remaining = Math.Max(0, _endsAtSeconds.Value - playTimeSeconds);
        if (remaining == _remainingSeconds) return false;
        _remainingSeconds = remaining;
        if (remaining <= 0)
        {
            _endsAtSeconds = null;
            _chargedHits = 0;
        }
        return true;
    }

    public bool TryApplyHit(ClickType clickType, double playTimeSeconds, out double damageMultiplier)
    {
        // 먼저 만료를 반영하고 유효한 타격에 현재 배율을 적용한다.
        bool changed = TryAdvance(playTimeSeconds);
        damageMultiplier = 1;
        if (clickType != ClickType.Manual && clickType != ClickType.Auto) return changed;
        if (IsActive)
        {
            damageMultiplier = _damageMultiplier;
            return changed;
        }
        if (clickType != ClickType.Manual) return changed;

        // 마지막 직접 타격부터 피버를 발동한다.
        _chargedHits++;
        if (_chargedHits >= _requiredHits)
        {
            _endsAtSeconds = playTimeSeconds + _durationSeconds;
            _remainingSeconds = _durationSeconds;
            damageMultiplier = _damageMultiplier;
        }
        return true;
    }
}
