using UnityEngine;
using UnityEngine.UI;

// HUD의 룰렛 버튼. 누르면 룰렛 창을 열고, 룰렛 기록이 바뀔 때마다 남은 횟수가 있을 때만 레드닷을 켠다. 회전 중에는 레드닷을 보류할 수 있다. 창을 자동으로 열지 않는다.
public class UI_RouletteButton : MonoBehaviour
{
    [SerializeField] private Button _rouletteButton;
    [SerializeField] private UI_RoulettePopup _popup;
    // 자식 RedDot. 남은 횟수가 1 이상일 때만 켠다.
    [SerializeField] private GameObject _redDot;

    // 켜져 있으면 레드닷을 다시 그리지 않는다.
    private bool _isRedDotHeld;

    // 버튼과 룰렛 변경을 구독하고 레드닷을 처음 한 번 그린다.
    private void Start()
    {
        // 버튼을 누르면 룰렛 창을 열도록 연결한다.
        _rouletteButton.onClick.AddListener(OnRouletteButtonClicked);

        // 로그인하지 않아 매니저에 기록이 없으면 구독도 그리기도 하지 않는다. 매니저가 LoginScene을 연다.
        if (RouletteManager.Instance == null || RouletteManager.Instance.Get() == null)
        {
            return;
        }

        // 기록이 바뀔 때마다 레드닷을 다시 그리도록 구독하고, 처음 한 번 그린다.
        RouletteManager.Instance.OnRouletteChanged += RefreshRedDot;
        RefreshRedDot(RouletteManager.Instance.Get());
    }

    // 구독을 해제한다.
    private void OnDestroy()
    {
        // Start에서 구독한 이벤트를 해제한다. 매니저가 먼저 파괴된 경우는 건너뛴다.
        if (RouletteManager.Instance != null)
        {
            RouletteManager.Instance.OnRouletteChanged -= RefreshRedDot;
        }
    }

    // 레드닷을 지금 상태로 고정한다. 풀 때까지 기록이 바뀌어도 레드닷은 그대로다.
    public void HoldRedDot()
    {
        _isRedDotHeld = true;
    }

    // 보류를 풀고 현재 상태로 한 번 다시 그린다.
    public void ReleaseRedDot()
    {
        _isRedDotHeld = false;

        // 종료 중에 매니저가 먼저 사라졌으면 그리지 않는다.
        if (RouletteManager.Instance == null || RouletteManager.Instance.Get() == null)
        {
            return;
        }

        RefreshRedDot(RouletteManager.Instance.Get());
    }

    // 남은 횟수가 있을 때만 레드닷을 켠다.
    private void RefreshRedDot(IReadOnlyRouletteSpins spins)
    {
        // 보류 중이면 그리지 않는다.
        if (_isRedDotHeld)
        {
            return;
        }

        // 남은 횟수는 매니저에게 묻는다.
        _redDot.SetActive(RouletteManager.Instance.GetRemaining() > 0);
    }

    private void OnRouletteButtonClicked()
    {
        // 룰렛 창을 연다.
        _popup.Open();
    }
}
