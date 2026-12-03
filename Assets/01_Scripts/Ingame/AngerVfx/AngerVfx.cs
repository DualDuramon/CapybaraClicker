using DG.Tweening;
using UnityEngine;

// 분노 이펙트 이미지를 점점 키우고, ±각도로 딱딱 흔들며 유지한 뒤 흐려지면 풀로 돌아가는 클래스
public class AngerVfx : MonoBehaviour, ISpawnable
{
    [Header("대상")]
    [SerializeField] private SpriteRenderer _vfxRenderer;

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

    // 연출이 재생 중인지 여부. 풀로 돌아가면 false가 된다
    public bool IsPlaying => _sequence != null && _sequence.IsActive();

    private void Awake()
    {
        // 렌더러 칸이 비어 있으면 이유를 남긴다
        if (_vfxRenderer == null)
        {
            Debug.LogError("VfxRenderer(SpriteRenderer) 칸이 비어 있다.", this);
            return;
        }

        // 프리팹에 둔 원래 크기, 회전, 색을 기억해 둔다
        _originalScale = _vfxRenderer.transform.localScale;
        _originalRotation = _vfxRenderer.transform.localRotation;
        _originalColor = _vfxRenderer.color;
    }

    private void OnDestroy()
    {
        // 오브젝트가 먼저 사라지면 남은 트윈을 끊는다
        _sequence?.Kill();
    }

    public void OnSpawned()
    {
        // 상태 초기화는 Show에서 한다
    }

    public void OnDespawned()
    {
        // 풀로 돌아갈 때 남은 트윈을 끊는다
        _sequence?.Kill();
        _sequence = null;
    }

    public void Show()
    {
        // 렌더러가 없으면 띄우지 않는다. 남아 쌓이지 않게 풀로 돌려보낸다
        if (_vfxRenderer == null)
        {
            Debug.LogError("이펙트 렌더러가 없어 분노 이펙트를 띄우지 못했다.", this);
            ObjectSpawnManager.DespawnOrDestroy(gameObject);
            return;
        }

        // 이미 재생 중인 연출이 있으면 끊고 크기, 회전, 색을 원래대로 되돌린다
        _sequence?.Kill();
        Transform vfxTransform = _vfxRenderer.transform;
        vfxTransform.localScale = _originalScale * _growStartScale;
        vfxTransform.localRotation = _originalRotation;
        _vfxRenderer.color = _originalColor;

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

        // 연출이 끝나면 풀로 돌려보낸다(매니저가 없으면 지운다)
        _sequence.OnComplete(() =>
        {
            _sequence = null;
            ObjectSpawnManager.DespawnOrDestroy(gameObject);
        });
    }
}
