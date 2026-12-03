using UnityEngine;

//Click시 Capybara가 Hitted되게
public class Capybara : MonoBehaviour
{
    [Header("피격 연출")]
    [SerializeField] private ScaleFeedback _scaleFeedback;
    [SerializeField] private FlashFeedback _flashFeedback;

    public void Hit(double damage)
    {
        //때린 대미지만큼 골드를 얻는다. 잘못된 값이면 경고만 남긴다.
        if (!GameManager.Instance.TryAddGold(damage))
        {
            Debug.LogWarning($"골드를 더하지 못했다. damage : {damage}");
        }

        //움찔과 번쩍임 연출을 재생한다.
        _scaleFeedback.Play();
        _flashFeedback.Play();
    }
}
