using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 기존 HUD 프리팹에 충전량과 피버 잔여 시간을 표시한다.
public sealed class UI_FeverGauge : MonoBehaviour
{
    [SerializeField] private FeverController _feverController;
    [SerializeField] private Image _fill;
    [SerializeField] private TextMeshProUGUI _percent;
    [SerializeField] private GameObject _banner;

    public static int GetDisplayPercent(IReadOnlyFeverState state)
    {
        // 충전량은 내림하고 남은 피버 시간은 올림한다.
        if (state == null) return 0;
        double percent = state.GaugeRatio * 100;
        return (int)(state.IsActive ? Math.Ceiling(percent) : Math.Floor(percent));
    }

    private void Start()
    {
        // 상태 변경을 구독하고 초기 표시를 그린다.
        if (_feverController != null) _feverController.OnFeverChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        // 컨트롤러가 남아 있으면 구독을 해제한다.
        if (_feverController != null) _feverController.OnFeverChanged -= Refresh;
    }

    private void Refresh()
    {
        // 충전 상태 또는 피버 잔여 시간을 표시한다.
        IReadOnlyFeverState state = _feverController != null ? _feverController.State : null;
        if (_fill != null) _fill.fillAmount = state != null ? (float)state.GaugeRatio : 0;
        if (_percent != null) _percent.text = $"{GetDisplayPercent(state)}%";
        if (_banner != null) _banner.SetActive(state != null && state.IsActive);
    }
}
