using DG.Tweening;
using UnityEngine;

// 맞았을 때 대상이 움찔(DOPunchScale)하는 연출을 재생하는 클래스
public class ScaleFeedback : MonoBehaviour, IFeedback
{
    [Header("대상")]
    [SerializeField] private Transform _target;

    [Header("움찔 (DOPunchScale)")]
    [SerializeField] private float _punchScale = 0.2f;
    [SerializeField] private float _punchDuration = 0.15f;
    [SerializeField] private int _punchVibrato = 5;
    [SerializeField] private float _punchElasticity = 0.5f;

    private Vector3 _originalScale;

    private void Awake()
    {
        if (_target == null)
        {
            _target = transform.parent;
        }

        // 원래 크기를 기억해 둔다
        _originalScale = _target.localScale;
    }

    public void Play(ClickInfo info)
    {
        // 재생 중이던 트윈을 끊고 크기를 원래대로 되돌린다
        _target.DOKill();
        _target.localScale = _originalScale;

        // 움찔 연출을 시작한다
        _target.DOPunchScale(Vector3.one * _punchScale, _punchDuration, _punchVibrato, _punchElasticity);
    }
}
