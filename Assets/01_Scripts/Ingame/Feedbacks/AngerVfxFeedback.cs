using DG.Tweening;
using UnityEngine;

// 씬에 둔 분노 이펙트 이미지를 켜서 점점 키우고, ±각도로 딱딱 흔들며 유지한 뒤 흐려지면 끄는 클래스
public class AngerVfxFeedback : MonoBehaviour, IFeedback
{
    [Header("대상")]
    [SerializeField] private SpriteRenderer _vfxRenderer;

    [Header("확률")]
    [Tooltip("호출됐을 때 이펙트를 띄울 확률(%)")]
    [SerializeField, Range(0f, 100f)] private float _chancePercent = 30f;

    [Header("커지기 (DOScale)")]
    [SerializeField] private float _growDuration = 0.4f;
    [SerializeField] private float _growStartScale = 0f;

    [Header("유지")]
    [SerializeField] private float _holdDuration = 2f;

    [Header("딱딱 흔들기 (±각도로 바로바로 전환)")]
    [SerializeField] private float _wiggleAngle = 45f;
    [SerializeField] private float _wiggleInterval = 0.08f;

    [Header("흐려지기")]
    [SerializeField] private float _fadeDuration = 0.3f;

    private Vector3 _originalScale;
    private Quaternion _originalRotation;
    private Color _originalColor;
    private Sequence _sequence;

    private void Awake()
    {
        // 필수 참조가 비어 있으면 어느 칸인지 알린다
        if (_vfxRenderer == null)
        {
            Debug.LogError("VfxRenderer(SpriteRenderer) 칸이 비어 있다.", this);
            return;
        }

        // 원래 크기, 회전, 색을 기억해 두고, 재생 전에는 보이지 않게 숨긴다
        _originalScale = _vfxRenderer.transform.localScale;
        _originalRotation = _vfxRenderer.transform.localRotation;
        _originalColor = _vfxRenderer.color;
        _vfxRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        // 오브젝트가 먼저 사라지면 남은 트윈을 끊는다
        _sequence?.Kill();
    }

    public void Play(ClickInfo info)
    {
        // 렌더러가 없는 채로는 진행하지 않는다
        if (_vfxRenderer == null)
        {
            Debug.LogError("이펙트 렌더러가 없어 분노 이펙트를 재생하지 못했다.", this);
            return;
        }

        // 이미 출력 중이면 끊지도 다시 시작하지도 않고 빠져나온다
        if (_sequence != null && _sequence.IsActive())
        {
            return;
        }

        // 확률에 당첨되지 않으면 빠져나온다
        if (Random.value * 100f >= _chancePercent)
        {
            return;
        }

        // 크기, 회전, 색을 원래대로 되돌린다
        Transform vfxTransform = _vfxRenderer.transform;
        vfxTransform.localScale = _originalScale * _growStartScale;
        vfxTransform.localRotation = _originalRotation;
        _vfxRenderer.color = _originalColor;

        // 이미지를 켠다. 위치는 씬에 둔 자리 그대로다
        _vfxRenderer.enabled = true;

        // 점점 커지고, 잠시 유지한 뒤 흐려지는 순서로 엮는다
        _sequence = DOTween.Sequence();
        _sequence.Insert(0f, vfxTransform.DOScale(_originalScale, _growDuration).SetEase(Ease.OutQuad));
        float fadeStartTime = _growDuration + _holdDuration;
        _sequence.Insert(fadeStartTime, _vfxRenderer.DOFade(0f, _fadeDuration));

        // 전체 시간 동안 +각도와 -각도를 바로바로 번갈아 적용한다
        float totalDuration = fadeStartTime + _fadeDuration;
        int stepCount = Mathf.CeilToInt(totalDuration / _wiggleInterval);
        for (int i = 0; i < stepCount; i++)
        {
            float angle = i % 2 == 0 ? _wiggleAngle : -_wiggleAngle;
            _sequence.InsertCallback(i * _wiggleInterval, () => vfxTransform.localRotation = _originalRotation * Quaternion.Euler(0f, 0f, angle));
        }

        // 연출이 끝나면 회전을 되돌리고 이미지를 끈다
        _sequence.OnComplete(() =>
        {
            vfxTransform.localRotation = _originalRotation;
            _vfxRenderer.enabled = false;
        });
    }
}
