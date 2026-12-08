using System;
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
        throw new NotImplementedException();
    }
}
