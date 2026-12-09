using System;

// 단조 증가 시각에서 백그라운드 구간을 제외한다.
public sealed class FeverClock
{
    private double _pausedSeconds;
    private double? _pausedAtSeconds;

    public double GetPlayTimeSeconds(double monotonicSeconds)
    {
        // 단조 시계의 유효한 값만 받아 정지 중에는 마지막 플레이 시각을 유지한다.
        if (double.IsNaN(monotonicSeconds) || double.IsInfinity(monotonicSeconds) || monotonicSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(monotonicSeconds));
        return (_pausedAtSeconds ?? monotonicSeconds) - _pausedSeconds;
    }

    public bool TrySetPaused(bool isPaused, double monotonicSeconds)
    {
        // 중복 신호는 무시하고 백그라운드 구간을 누적한다.
        if (double.IsNaN(monotonicSeconds) || double.IsInfinity(monotonicSeconds) || monotonicSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(monotonicSeconds));
        if (isPaused == _pausedAtSeconds.HasValue) return false;
        if (isPaused)
            _pausedAtSeconds = monotonicSeconds;
        else
        {
            _pausedSeconds += monotonicSeconds - _pausedAtSeconds.Value;
            _pausedAtSeconds = null;
        }
        return true;
    }
}
