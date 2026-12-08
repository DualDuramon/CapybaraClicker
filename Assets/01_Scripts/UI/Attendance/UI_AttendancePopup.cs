using System;
using UnityEngine;
using UnityEngine.UI;

// 출석 창. 7칸에 보상을 채우고 CloseButton으로만 닫는다.
public class UI_AttendancePopup : MonoBehaviour
{
    [SerializeField] private Button _closeButton;
    // Slot1~Slot7 순서.
    [SerializeField] private UI_AttendanceSlot[] _slots;
    // UI_ic_gold.
    [SerializeField] private Sprite _goldSprite;
    // UI_ic_gem.
    [SerializeField] private Sprite _gemSprite;

    // 창을 연다. 루트 오브젝트를 켠다.
    public void Open()
    {
        throw new NotImplementedException();
    }

    // 칸마다 GetReward(day)를 받아 그리고, 닫기 버튼을 연결한다.
    private void Start()
    {
        throw new NotImplementedException();
    }

    // 루트 오브젝트를 끈다.
    private void Close()
    {
        throw new NotImplementedException();
    }
}
