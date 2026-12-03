using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 오브젝트 풀링 창구. 프리팹과 카테고리를 넘겨 스폰하고, 다 쓰면 Despawn(gameObject)로 출신 풀에 돌려준다
[DefaultExecutionOrder(-1000)]
public class ObjectSpawnManager : SingletonBehaviour<ObjectSpawnManager>
{
    [Tooltip("이 씬에서 쓰는 풀들. 같은 종류의 풀은 하나만 둔다")]
    [SerializeField] private SpawnPool[] _pools;

    private readonly Dictionary<GameObject, SpawnPool> _poolByPrefab = new Dictionary<GameObject, SpawnPool>();
    private readonly Dictionary<GameObject, SpawnPool> _poolByInstance = new Dictionary<GameObject, SpawnPool>();
    // 지연 반환 타이머가 그사이 반환·재스폰된 인스턴스를 회수하지 않도록 스폰마다 번호를 올린다
    private readonly Dictionary<GameObject, int> _spawnIdByInstance = new Dictionary<GameObject, int>();
    private readonly HashSet<GameObject> _warnedPrefabs = new HashSet<GameObject>();

    private void OnDestroy()
    {
        // 추적 정보를 비운다
        _poolByPrefab.Clear();
        _poolByInstance.Clear();
        _spawnIdByInstance.Clear();
        _warnedPrefabs.Clear();
    }

    // 매니저가 있으면 category 풀에서 스폰하고, 없으면 Instantiate한다
    public static T SpawnOrInstantiate<T>(T prefab, Vector3 position, Quaternion rotation, SpawnCategory category) where T : Component
    {
        return Instance != null ? Instance.Spawn(prefab, position, rotation, category) : Instantiate(prefab, position, rotation);
    }

    // 매니저가 있으면 category 풀에서 스폰하고, 없으면 Instantiate한다
    public static GameObject SpawnOrInstantiate(GameObject prefab, Vector3 position, Quaternion rotation, SpawnCategory category)
    {
        return Instance != null ? Instance.Spawn(prefab, position, rotation, category) : Instantiate(prefab, position, rotation);
    }

    // 매니저가 있으면 풀로 돌려보내고(풀 출신이 아니면 파괴), 없으면 Destroy한다
    public static void DespawnOrDestroy(GameObject instance, float delay = 0f)
    {
        if (instance == null)
        {
            return;
        }

        // 매니저가 있으면 매니저에 맡긴다
        if (Instance != null)
        {
            Instance.Despawn(instance, delay);
            return;
        }

        // 매니저가 없으면 그냥 파괴한다
        Destroy(instance, Mathf.Max(0f, delay));
    }

    // 프리팹을 category 풀에 등록하고 prewarmCount개까지 미리 만든다. 예: Register(prefab, SpawnCategory.Vfx, 4)
    public void Register(GameObject prefab, SpawnCategory category, int prewarmCount = 0)
    {
        if (prefab == null)
        {
            return;
        }

        // category 풀이 없으면 등록하지 못한다
        SpawnPool pool = GetPool(category);
        if (pool == null)
        {
            Debug.LogWarning($"[{nameof(ObjectSpawnManager)}] {category} 풀이 없어 {prefab.name}을(를) 등록하지 못했습니다.", this);
            return;
        }

        // 이미 다른 풀에 등록된 프리팹이면 옮기지 않는다
        SpawnPool registered = FindPool(prefab);
        if (registered != null && registered != pool)
        {
            Debug.LogWarning($"[{nameof(ObjectSpawnManager)}] {prefab.name}은(는) 이미 {registered.Category} 풀에 등록되어 있어 {category} 풀에 등록하지 않습니다.", this);
            return;
        }

        // 풀에 등록하고 캐시에 기록한다
        pool.Register(prefab, prewarmCount);
        _poolByPrefab[prefab] = pool;
    }

    // category 종류의 풀. 없으면 null
    public SpawnPool GetPool(SpawnCategory category)
    {
        if (_pools == null)
        {
            return null;
        }

        foreach (SpawnPool pool in _pools)
        {
            if (pool != null && pool.Category == category)
            {
                return pool;
            }
        }

        return null;
    }

    // 프리팹을 스폰하고 같은 종류의 컴포넌트를 돌려준다
    public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation, SpawnCategory category) where T : Component
    {
        if (prefab == null)
        {
            return null;
        }

        GameObject instance = Spawn(prefab.gameObject, position, rotation, category);
        return instance != null ? instance.GetComponent<T>() : null;
    }

    // 등록된 프리팹은 등록된 풀에서, 처음 보는 프리팹은 category 풀에서 꺼낸다. category 풀이 없을 때만 풀링 없이 Instantiate한다
    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, SpawnCategory category)
    {
        if (prefab == null)
        {
            return null;
        }

        // 프리팹이 등록된 풀을 찾는다
        SpawnPool pool = FindPool(prefab);
        if (pool == null)
        {
            // 등록된 풀이 없으면 category 풀을 쓴다. 그것도 없으면 한 번 경고하고 그냥 만든다
            pool = GetPool(category);
            if (pool == null)
            {
                if (_warnedPrefabs.Add(prefab))
                {
                    Debug.LogWarning($"[{nameof(ObjectSpawnManager)}] {category} 풀이 없어 {prefab.name}을(를) 풀링 없이 생성합니다.", this);
                }

                return Instantiate(prefab, position, rotation);
            }

            // 처음 보는 프리팹: 풀이 Spawn에서 등록·생성하고 로그를 남긴다
            _poolByPrefab[prefab] = pool;
        }
        else if (pool.Category != category && _warnedPrefabs.Add(prefab))
        {
            Debug.LogWarning($"[{nameof(ObjectSpawnManager)}] {prefab.name}은(는) 이미 {pool.Category} 풀에 등록되어 있어 요청한 {category} 풀 대신 그 풀에서 꺼냅니다.", prefab);
        }

        // 풀에서 꺼내고 출신 풀과 스폰 번호를 기록한다
        GameObject instance = pool.Spawn(prefab, position, rotation);
        _poolByInstance[instance] = pool;
        _spawnIdByInstance[instance] = _spawnIdByInstance.TryGetValue(instance, out int spawnId) ? spawnId + 1 : 1;
        return instance;
    }

    // 인스턴스를 출신 풀로 돌려보낸다. 풀 출신이 아니면 파괴한다. 이미 돌아간 인스턴스면 무시한다
    public void Despawn(GameObject instance)
    {
        if (instance == null)
        {
            return;
        }

        // 풀 출신이면 풀로 돌려보낸다
        if (_poolByInstance.TryGetValue(instance, out SpawnPool pool) && pool != null)
        {
            pool.Despawn(instance);
            return;
        }

        // 풀 출신이 아니면 파괴한다
        Destroy(instance);
    }

    // delay초 뒤에 인스턴스를 출신 풀로 돌려보낸다. Destroy(gameObject, delay) 대신 쓴다
    public void Despawn(GameObject instance, float delay)
    {
        if (instance == null)
        {
            return;
        }

        // 지연이 없으면 바로 돌려보낸다
        if (delay <= 0f)
        {
            Despawn(instance);
            return;
        }

        // 풀 출신이 아니면 지연 파괴한다
        if (!_poolByInstance.ContainsKey(instance))
        {
            Destroy(instance, delay);
            return;
        }

        // 지금 스폰 번호를 들고 타이머를 건다
        StartCoroutine(DespawnAfter(instance, _spawnIdByInstance[instance], delay));
    }

    // 모든 풀에서 현재 스폰되어 있는 오브젝트를 즉시 돌려받는다
    public void DespawnAll()
    {
        if (_pools == null)
        {
            return;
        }

        foreach (SpawnPool pool in _pools)
        {
            if (pool != null)
            {
                pool.DespawnAll();
            }
        }
    }

    // category 종류의 풀에서 현재 스폰되어 있는 오브젝트를 즉시 돌려받는다
    public void DespawnAll(SpawnCategory category)
    {
        SpawnPool pool = GetPool(category);
        if (pool != null)
        {
            pool.DespawnAll();
        }
    }

    // 등록 정보를 캐시에서 찾고, 없으면 풀 인스펙터 등록 목록에서 찾는다
    private SpawnPool FindPool(GameObject prefab)
    {
        // 캐시에 있으면 바로 돌려준다
        if (_poolByPrefab.TryGetValue(prefab, out SpawnPool cached) && cached != null)
        {
            return cached;
        }

        if (_pools == null)
        {
            return null;
        }

        // 풀마다 등록 여부를 묻고 찾으면 캐시에 넣는다
        foreach (SpawnPool pool in _pools)
        {
            if (pool != null && pool.Contains(prefab))
            {
                _poolByPrefab[prefab] = pool;
                return pool;
            }
        }

        return null;
    }

    private IEnumerator DespawnAfter(GameObject instance, int spawnId, float delay)
    {
        // delay초 기다린다
        yield return new WaitForSeconds(delay);

        // 그사이 파괴됐거나, 반환됐다가 다시 스폰됐다면 이 타이머는 지난 스폰의 것이다
        if (instance == null)
        {
            yield break;
        }

        if (!_spawnIdByInstance.TryGetValue(instance, out int currentId) || currentId != spawnId)
        {
            yield break;
        }

        Despawn(instance);
    }
}
