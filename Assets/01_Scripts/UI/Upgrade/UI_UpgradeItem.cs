using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_UpgradeItem : MonoBehaviour
{
    [SerializeField] private UpgradeType _upgradeType;
    [SerializeField] private TextMeshProUGUI _levelText;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private TextMeshProUGUI _costText;
    [SerializeField] private Button _buyButton;

    private PurchaseUpgradeUseCase _purchaseUpgradeUseCase;

    private void Start()
    {
        _purchaseUpgradeUseCase = new PurchaseUpgradeUseCase();

        _buyButton.onClick.AddListener(OnBuyButtonClicked);
        Refresh(UpgradeManager.Instance.Get(_upgradeType));

        // 재화가 바뀌면 살 수 있는지(버튼 활성화)가 달라지므로 다시 그린다.
        CurrencyManager.Instance.OnCurrencyChanged += OnCurrencyChanged;
        UpgradeManager.Instance.OnUpgradeChanged += Refresh;
    }

    private void OnDestroy()
    {
        // Start에서 구독한 이벤트를 해제한다. 매니저가 먼저 파괴된 경우는 건너뛴다.
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCurrencyChanged -= OnCurrencyChanged;
        }

        if (UpgradeManager.Instance != null)
        {
            UpgradeManager.Instance.OnUpgradeChanged -= Refresh;
        }
    }

    // 재화가 바뀌었을 때 이 아이템의 업그레이드를 다시 그린다.
    private void OnCurrencyChanged()
    {
        Refresh(UpgradeManager.Instance.Get(_upgradeType));
    }

    private void Refresh(IReadOnlyUpgrade upgrade)
    {
        // 다른 종류의 업그레이드가 바뀐 알림이면 이 아이템은 그릴 것이 없다.
        if (upgrade.Type != _upgradeType)
        {
            return;
        }

        _levelText.text = $"Lv. {upgrade.Level}";
        _nameText.text = upgrade.Spec.Name;
        _descriptionText.text = string.Format(upgrade.Spec.DescriptionFormat, upgrade.Effect);
        _costText.text = upgrade.IsMaxLevel ? "MAX" : upgrade.Cost.ToFormattedString();

        _buyButton.interactable = _purchaseUpgradeUseCase.CanExecute(_upgradeType);
    }

    private void OnBuyButtonClicked()
    {
        Debug.Log("구매버튼 클릭!");
        Currency cost = UpgradeManager.Instance.Get(_upgradeType).Cost;

        _purchaseUpgradeUseCase.Execute(_upgradeType);

    }
}
