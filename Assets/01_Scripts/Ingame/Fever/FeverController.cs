using System;
using UnityEngine;
// 씬에서 피버 상태를 초기화하고 충전 변경을 알린다.
public sealed class FeverController : MonoBehaviour
{
    [SerializeField] private FeverConfig _config;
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
        _state = new FeverState(_config.RequiredHits);
    }
    public bool TryCharge(ClickType clickType)
    {
        // 충전량이 바뀐 경우에만 알린다.
        if (_state == null || !_state.TryCharge(clickType)) return false;
        OnFeverChanged?.Invoke();
        return true;
    }
}