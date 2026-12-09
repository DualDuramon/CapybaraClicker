// HUD에 현재 충전 상태를 읽기 전용으로 제공한다.
public interface IReadOnlyFeverState
{
    int ChargedHits { get; }
    double ChargeRatio { get; }
    bool IsActive { get; }
    double RemainingSeconds { get; }
    double GaugeRatio { get; }
}
