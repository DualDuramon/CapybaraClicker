using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 출석 창의 한 칸. 몇 일차인지와 보상(아이콘·양)을 그린다.
public class UI_AttendanceSlot : MonoBehaviour
{
    // Day: "{day}일차\n+{양} {골드|젬}".
    [SerializeField] private TextMeshProUGUI _dayText;
    // Coin.
    [SerializeField] private Image _coinImage;
    // Amount: 양.
    [SerializeField] private TextMeshProUGUI _amountText;

    // 이 칸이 몇 일차이고 무엇을 주는지 그린다.
    public void SetReward(int day, Currency reward, Sprite icon)
    {
        // 보상 종류의 한글 이름을 정한다. 테이블 검사로 골드·젬만 들어온다.
        string currencyName = reward.Type == CurrencyType.Gold ? "골드" : "젬";

        // 몇 일차인지와 무엇을 얼마나 주는지 적는다.
        _dayText.text = $"{day}일차\n+{reward.ToFormattedString()} {currencyName}";

        // 보상 종류에 맞는 아이콘으로 바꿔 끼운다.
        _coinImage.sprite = icon;

        // 양을 적는다.
        _amountText.text = reward.ToFormattedString();
    }
}
