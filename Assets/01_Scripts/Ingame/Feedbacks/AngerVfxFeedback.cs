using UnityEngine;

// 확률에 당첨되면 지정한 Transform(Anchor) 위치에 분노 이펙트 프리팹(AngerVfx)을 띄우는 클래스
public class AngerVfxFeedback : MonoBehaviour, IFeedback
{
    [Header("분노 이펙트 프리팹")]
    [SerializeField] private AngerVfx _angerVfxPrefab;

    [Header("띄울 위치")]
    [SerializeField] private Transform _anchor;

    [Header("확률")]
    [Tooltip("호출됐을 때 이펙트를 띄울 확률(%)")]
    [SerializeField, Range(0f, 100f)] private float _chancePercent = 30f;

    private AngerVfx _currentVfx;

    private void Awake()
    {
        // 필수 참조가 비어 있으면 어느 칸인지 알린다
        if (_angerVfxPrefab == null)
        {
            Debug.LogError("AngerVfx 프리팹 칸이 비어 있다.", this);
        }

        if (_anchor == null)
        {
            Debug.LogError("Anchor(Transform) 칸이 비어 있다.", this);
        }
    }

    public void Play(ClickInfo info)
    {
        // 프리팹이나 위치(Anchor)가 없는 채로는 진행하지 않는다
        if (_angerVfxPrefab == null || _anchor == null)
        {
            Debug.LogError("AngerVfx 프리팹이나 위치(Anchor)가 없어 분노 이펙트를 띄우지 못했다.", this);
            return;
        }

        // 이미 띄운 이펙트가 남아 있으면 새로 띄우지 않는다
        if (_currentVfx != null)
        {
            return;
        }

        // 확률에 당첨되지 않으면 빠져나온다
        if (Random.value * 100f >= _chancePercent)
        {
            return;
        }

        // Anchor 위치에 프리팹을 만들고 연출을 시작시킨다. z는 프리팹의 값을 유지한다
        Vector3 spawnPosition = new Vector3(_anchor.position.x, _anchor.position.y, _angerVfxPrefab.transform.position.z);
        _currentVfx = Instantiate(_angerVfxPrefab, spawnPosition, _angerVfxPrefab.transform.rotation);
        _currentVfx.Show();
    }
}
