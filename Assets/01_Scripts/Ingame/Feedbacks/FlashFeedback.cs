using DG.Tweening;
using UnityEngine;

// 맞았을 때 스프라이트가 번쩍이는(flash) 연출을 재생하는 클래스
public class FlashFeedback : MonoBehaviour, IFeedback
{
    [Header("대상")]
    [SerializeField] private SpriteRenderer _renderer;

    [Header("번쩍임 flash")]
    [SerializeField] private Color _flashColor = Color.red;
    [SerializeField] private float _flashDuration = 0.2f;

    private Color _originalColor;

    private void Awake()
    {
        if (_renderer == null)
        {
            _renderer = GetComponent<SpriteRenderer>();
        }
        // 원래 색을 기억해 둔다
        _originalColor = _renderer.color;
    }

    public void Play(ClickInfo info)
    {
        // 재생 중이던 트윈을 끊는다
        _renderer.DOKill();

        // 번쩍이는 색으로 바꾼 뒤 원래 색으로 돌아오게 한다
        _renderer.color = _flashColor;
        _renderer.DOColor(_originalColor, _flashDuration);
    }
}
