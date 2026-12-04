using TMPro;
using UnityEngine;

//골드와 젬 표시를 GameManager의 OnCurrencyChanged가 올 때만 갱신하는 UI
public class UI_Currency : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _goldText;
    [SerializeField] private TextMeshProUGUI _gemText;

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
        //현재 골드와 젬을 글자로 바꿔 보여준다.
        _goldText.text = CurrencyManager.Instance.Get(CurrencyType.Gold).ToFormattedString();
        _gemText.text = CurrencyManager.Instance.Get(CurrencyType.Gem).ToFormattedString();
    }
}
