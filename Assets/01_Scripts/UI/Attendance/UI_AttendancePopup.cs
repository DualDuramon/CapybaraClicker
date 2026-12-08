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
        // 꺼져 있던 창을 켠다. 처음 켤 때 Start가 불려 칸을 채운다.
        gameObject.SetActive(true);
    }

    // 칸마다 GetReward(day)를 받아 그리고, 닫기 버튼을 연결한다.
    private void Start()
    {
        // 창은 닫기 버튼으로만 닫는다.
        _closeButton.onClick.AddListener(Close);

        for (int i = 0; i < _slots.Length; i++)
        {
            // 칸 순서는 0부터, 일차는 1부터 센다.
            int day = i + 1;
            Currency reward = AttendanceManager.Instance.GetReward(day);

            // 보상 종류에 맞는 아이콘을 골라 칸에 그린다. 테이블 검사로 골드·젬만 들어온다.
            Sprite icon = reward.Type == CurrencyType.Gold ? _goldSprite : _gemSprite;
            _slots[i].SetReward(day, reward, icon);
        }
    }

    // 루트 오브젝트를 끈다.
    private void Close()
    {
        // 창을 끈다.
        gameObject.SetActive(false);
    }
}
