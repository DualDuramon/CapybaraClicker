using System;
// 직접 타격 횟수를 기록하고 충전 비율을 계산한다.
public sealed class FeverState : IReadOnlyFeverState
{
    private readonly int _requiredHits;
    private int _chargedHits;
    public FeverState(int requiredHits)
    {
        // 발동 횟수를 검증한다.
        if (requiredHits <= 0) throw new ArgumentOutOfRangeException(nameof(requiredHits));
        _requiredHits = requiredHits;
    }
    public int ChargedHits => _chargedHits;
    public double ChargeRatio => (double)_chargedHits / _requiredHits;
    public bool TryCharge(ClickType clickType)
    {
        // 직접 타격만 발동 직전까지 충전한다.
        if (clickType != ClickType.Manual || _chargedHits >= _requiredHits - 1) return false;
        _chargedHits++;
        return true;
    }
}