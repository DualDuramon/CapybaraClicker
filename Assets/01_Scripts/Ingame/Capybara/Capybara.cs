using UnityEngine;

//Click시 Capybara가 Hitted되게
public class Capybara : MonoBehaviour
{
    [Header("피격 연출")]
    private IFeedback[] _hitFeedbacks;

    private void Awake()
    {
        _hitFeedbacks = GetComponentsInChildren<IFeedback>();
    }

    public void Hit(double damage)
    {
        //때린 대미지만큼 골드를 얻는다. 잘못된 값이면 경고만 남긴다.
        if (!GameManager.Instance.TryAddGold(damage))
        {
            Debug.LogWarning($"골드를 더하지 못했다. damage : {damage}");
        }

        foreach (IFeedback feedback in _hitFeedbacks)
        {
            feedback.Play();
        }
    }
}
