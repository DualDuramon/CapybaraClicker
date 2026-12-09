using TMPro;
using UnityEngine;
using UnityEngine.UI;
// 기존 HUD 프리팹에 충전 비율과 배너 초기 상태를 표시한다.
public sealed class UI_FeverGauge : MonoBehaviour
{
    [SerializeField] private FeverController _feverController;
    [SerializeField] private Image _fill;
    [SerializeField] private TextMeshProUGUI _percent;
    [SerializeField] private GameObject _banner;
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
        // 설정 오류 시 빈 게이지를 표시한다.
        double ratio = _feverController != null && _feverController.State != null ? _feverController.State.ChargeRatio : 0;
        if (_fill != null) _fill.fillAmount = (float)ratio;
        if (_percent != null) _percent.text = $"{(int)(ratio * 100)}%";
        if (_banner != null) _banner.SetActive(false);
    }
}