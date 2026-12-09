using System;
using UnityEngine;

// 단조 증가 시계로 피버 상태와 변경 이벤트를 관리한다.
public sealed class FeverController : MonoBehaviour
{
    [SerializeField] private FeverConfig _config;
    private readonly FeverClock _clock = new FeverClock();
    private FeverState _state;
    public IReadOnlyFeverState State => _state;
    public event Action OnFeverChanged;

    private void Awake()
    {
        // 설정 오류 시 피버만 비활성화한다.
        if (_config == null || !_config.IsValid)
        {
            Debug.LogError("피버 설정이 없거나 유효하지 않습니다.", this);
            return;
        }
        _state = new FeverState(_config.RequiredHits, _config.DurationSeconds, _config.DamageMultiplier);
    }

    private void Update()
    {
        // 남은 시간이 바뀐 경우 화면에 알린다.
        if (_state != null && _state.TryAdvance(GetPlayTimeSeconds())) OnFeverChanged?.Invoke();
    }

    private double GetPlayTimeSeconds()
    {
        // 기기 날짜에 영향받지 않는 경과 시간을 사용한다.
        return _clock.GetPlayTimeSeconds(Time.realtimeSinceStartupAsDouble);
    }

    private void OnApplicationPause(bool isPaused)
    {
        // 전환 시각을 기록하고 보정된 시각으로 현재 상태를 갱신한다.
        double now = Time.realtimeSinceStartupAsDouble;
        if (!_clock.TrySetPaused(isPaused, now)) return;
        if (_state != null && _state.TryAdvance(_clock.GetPlayTimeSeconds(now))) OnFeverChanged?.Invoke();
    }

    public double GetHitMultiplier(ClickType clickType)
    {
        // 타격과 만료를 같은 시각에 판정한다.
        if (_state == null) return 1;
        bool changed = _state.TryApplyHit(clickType, GetPlayTimeSeconds(), out double multiplier);
        if (changed) OnFeverChanged?.Invoke();
        return multiplier;
    }

    public bool TryCharge(ClickType clickType)
    {
        // 기존 충전 API의 변경을 알린다.
        if (_state == null || !_state.TryCharge(clickType)) return false;
        OnFeverChanged?.Invoke();
        return true;
    }
}
