using UnityEngine;

//Click시 Capybara가 Hitted되게
public class Capybara : MonoBehaviour
{
    [SerializeField] private FeverController _feverController;

    [Header("피격 연출")]
    [SerializeField] private FeedbackContainer _hitFeedback;

    public void Hit(ClickInfo info)
    {
        // 직접 타격이면 피버 게이지를 충전한다.
        if (_feverController != null)
        {
            _feverController.TryCharge(info.ClickType);
        }

        //때린 대미지만큼 골드를 얻는다. 잘못된 값이면 경고만 남긴다.
        if (!CurrencyManager.Instance.TryAddCurrency(CurrencyType.Gold, info.Damage))
        {
            Debug.LogWarning($"골드를 더하지 못했다. damage : {info.Damage}");
        }

        //클릭 정보를 넘겨 피격 연출을 재생한다.
        _hitFeedback.Play(info);
    }
}
