//시나리오
// "돈으로 업그레이드를 산다" 처럼 여러 도메인들이 협력해서 무언가를 작업하는 책임
// 업그레이드 하나를 사는 일(비용 뺴기 + 레벨 올리기)를 맡는 유스케이스 클래스
public class PurchaseUpgradeUseCase
{
    //실행가능 여부
    public bool CanExecute(UpgradeType type)
    {
        IReadOnlyUpgrade upgrade = UpgradeManager.Instance.Get(type);
        if (upgrade.IsMaxLevel) return false;

        Currency cost = upgrade.Cost;
        return CurrencyManager.Instance.Get(cost.Type) >= cost;
    }

    //시나리오 실행
    public bool Execute(UpgradeType type)
    {
        if (!CanExecute(type)) return false;

        Currency cost = UpgradeManager.Instance.Get(type).Cost;
        if (!CurrencyManager.Instance.TrySpend(cost))
        {
            return false;
        }

        return UpgradeManager.Instance.TryLevelUp(type);
    }
}
