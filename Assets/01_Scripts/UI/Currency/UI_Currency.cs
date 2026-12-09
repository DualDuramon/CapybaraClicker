using TMPro;
using UnityEngine;

//골드와 젬 표시를 GameManager의 OnCurrencyChanged가 올 때만 갱신하는 UI. 룰렛 회전 중에는 젬 표시를 잠시 보류할 수 있다.
public class UI_Currency : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _goldText;
    [SerializeField] private TextMeshProUGUI _gemText;

    // 켜져 있으면 젬 글자를 갱신하지 않는다(골드는 계속 갱신한다).
    private bool _isGemHeld;

    private void Start()
    {
        //모든 Awake가 끝난 뒤라 GameManager.Instance가 준비돼 있다. 변화 이벤트를 구독한다.
        CurrencyManager.Instance.OnCurrencyChanged += Refresh;

        //처음 한 번은 현재 값을 보여준다.
        Refresh();
    }

    private void OnDestroy()
    {
        //종료 중에 GameManager가 먼저 사라졌을 수 있으니 확인하고 구독을 해제한다.
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCurrencyChanged -= Refresh;
        }
    }

    public void Refresh()
    {
        //현재 골드를 글자로 바꿔 보여준다.
        _goldText.text = CurrencyManager.Instance.Get(CurrencyType.Gold).ToFormattedString();

        //젬은 보류 중이 아닐 때만 갱신한다.
        if (!_isGemHeld)
        {
            _gemText.text = CurrencyManager.Instance.Get(CurrencyType.Gem).ToFormattedString();
        }
    }

    // 젬 글자를 지금 값으로 고정한다. 풀 때까지 젬이 바뀌어도 화면은 그대로다.
    public void HoldGem()
    {
        _isGemHeld = true;
    }

    // 젬 보류를 풀고 현재 값으로 한 번 다시 그린다.
    public void ReleaseGem()
    {
        _isGemHeld = false;

        // 종료 중에 매니저가 먼저 사라졌으면 그리지 않는다.
        if (CurrencyManager.Instance == null)
        {
            return;
        }

        Refresh();
    }
}
