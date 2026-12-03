using UnityEngine;

// 맞은 위치에서 랜덤하게 벗어난 곳에 대미지 숫자(DamageFloater)를 띄우는 클래스
public class DamageFloaterFeedback : MonoBehaviour, IFeedback
{
    [Header("대미지 숫자 프리팹")]
    [SerializeField] private DamageFloater _damageFloaterPrefab;

    [Header("랜덤 offset (맞은 위치 기준 ±범위)")]
    [SerializeField] private float _offsetRangeX = 0.5f;
    [SerializeField] private float _offsetRangeY = 0.3f;

    private void Awake()
    {
        // 프리팹 칸이 비어 있으면 이유를 남긴다
        if (_damageFloaterPrefab == null)
        {
            Debug.LogError("DamageFloater 프리팹 칸이 비어 있다.", this);
        }
    }

    public void Play(ClickInfo info)
    {
        // 프리팹이 없는 채로는 진행하지 않는다
        if (_damageFloaterPrefab == null)
        {
            Debug.LogError("DamageFloater 프리팹이 없어 대미지 숫자를 띄우지 못했다.", this);
            return;
        }

        // 맞은 위치에 x, y 랜덤 offset을 더한다
        Vector2 offset = new Vector2(
            Random.Range(-_offsetRangeX, _offsetRangeX),
            Random.Range(-_offsetRangeY, _offsetRangeY));
        ClickInfo offsetInfo = new ClickInfo(info.Damage, info.HitPosition + offset, info.ClickType);

        // Floater 풀에서 꺼내고(매니저가 없으면 생성) offset이 적용된 클릭 정보로 숫자를 띄운다. 위치는 Show에서 잡는다
        Transform prefabTransform = _damageFloaterPrefab.transform;
        DamageFloater floater = ObjectSpawnManager.SpawnOrInstantiate(_damageFloaterPrefab, prefabTransform.position, prefabTransform.rotation, SpawnCategory.Floater);
        floater.Show(offsetInfo);
    }
}
