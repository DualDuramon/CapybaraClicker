using UnityEngine;

// 타격에 피버 배율을 적용하고 골드와 피격 연출을 처리한다.
public class Capybara : MonoBehaviour
{
    [SerializeField] private FeverController _feverController;
    [Header("피격 연출")]
    [SerializeField] private FeedbackContainer _hitFeedback;

    public void Hit(ClickInfo info)
    {
        // 원래 위치와 타격 종류를 유지한 최종 대미지를 만든다.
        double multiplier = _feverController != null ? _feverController.GetHitMultiplier(info.ClickType) : 1;
        ClickInfo finalInfo = new ClickInfo(info.Damage * multiplier, info.HitPosition, info.ClickType);

        // 최종 대미지를 골드와 피격 연출에 전달한다.
        if (!CurrencyManager.Instance.TryAddCurrency(CurrencyType.Gold, finalInfo.Damage))
        {
            Debug.LogWarning($"골드를 더하지 못했다. damage : {finalInfo.Damage}");
        }
        _hitFeedback.Play(finalInfo);
    }
}
