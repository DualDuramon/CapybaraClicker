using System.Collections.Generic;
using UnityEngine;

// 프리팹별 인스턴스를 비활성 보관소(_storage)에 모아 두고 재사용하는 풀. 씬에 종류마다 하나씩 두고 인스펙터에서 Category를 지정한다
public class SpawnPool : MonoBehaviour, ISpawnPool
{
    private const string StorageName = "_storage";

    [Tooltip("이 풀의 종류. ObjectSpawnManager가 이 값으로 풀을 찾는다")]
    [SerializeField] private SpawnCategory _category;

    [Tooltip("이 풀에서 관리할 프리팹과 미리 만들어 둘 개수")]
    [SerializeField] private List<SpawnPoolEntry> _entries = new List<SpawnPoolEntry>();

    private readonly Dictionary<GameObject, Stack<GameObject>> _idleByPrefab = new Dictionary<GameObject, Stack<GameObject>>();
    private readonly Dictionary<GameObject, int> _createdCountByPrefab = new Dictionary<GameObject, int>();
    private readonly Dictionary<GameObject, GameObject> _prefabByInstance = new Dictionary<GameObject, GameObject>();
    private readonly Dictionary<GameObject, ISpawnable[]> _spawnablesByInstance = new Dictionary<GameObject, ISpawnable[]>();
    private readonly HashSet<GameObject> _activeInstances = new HashSet<GameObject>();
    private readonly List<GameObject> _despawnBuffer = new List<GameObject>();

    private Transform _storage;
    private bool _isInitialized;

    public SpawnCategory Category => _category;

    // 현재 꺼내져 있는 인스턴스 수
    public int ActiveCount => _activeInstances.Count;

    private void Awake()
    {
        // 보관소를 만들고 Entries의 프리팹을 미리 채운다
        EnsureInitialized();
    }

    private void OnDestroy()
    {
        // 추적 정보를 비운다
        _idleByPrefab.Clear();
        _createdCountByPrefab.Clear();
        _prefabByInstance.Clear();
        _spawnablesByInstance.Clear();
        _activeInstances.Clear();
    }

    public bool Contains(GameObject prefab)
    {
        // 초기화가 끝난 뒤 등록 목록에서 찾는다
        EnsureInitialized();
        return prefab != null && _idleByPrefab.ContainsKey(prefab);
    }

    public void Register(GameObject prefab, int prewarmCount)
    {
        if (prefab == null)
        {
            return;
        }

        // 처음 보는 프리팹이면 대기열을 만든다
        EnsureInitialized();
        if (!_idleByPrefab.TryGetValue(prefab, out Stack<GameObject> idle))
        {
            idle = new Stack<GameObject>();
            _idleByPrefab.Add(prefab, idle);
            _createdCountByPrefab.Add(prefab, 0);
        }

        // 만든 수가 prewarmCount가 될 때까지 미리 만들어 대기열에 넣는다
        while (_createdCountByPrefab[prefab] < prewarmCount)
        {
            idle.Push(CreateInstance(prefab));
        }
    }

    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
        {
            return null;
        }

        // 미리 등록하지 않은 프리팹은 여기서 등록한다. 사전 생성이 필요하면 Entries에 추가하라고 알린다
        if (!Contains(prefab))
        {
            Debug.LogWarning($"[{nameof(SpawnPool)}] 등록되지 않은 프리팹 {prefab.name}을(를) {_category} 풀에 새로 등록합니다. 미리 만들어 두려면 이 풀의 Entries에 추가하세요.", this);
            Register(prefab, 0);
        }

        // 대기 중인 인스턴스를 꺼내고, 없으면 새로 만든다
        GameObject instance = TakeIdle(prefab);
        if (instance == null)
        {
            instance = CreateInstance(prefab);
        }

        // 비활성 보관소 안에서 위치를 먼저 잡은 뒤 활성 부모로 옮긴다. OnEnable이 새 위치에서 불린다
        Transform instanceTransform = instance.transform;
        instanceTransform.localScale = prefab.transform.localScale;
        instanceTransform.SetPositionAndRotation(position, rotation);
        instanceTransform.SetParent(transform, true);

        // 활성 목록에 넣고 켠다
        _activeInstances.Add(instance);
        if (!instance.activeSelf)
        {
            instance.SetActive(true);
        }

        // 스폰 콜백을 부른다
        foreach (ISpawnable spawnable in _spawnablesByInstance[instance])
        {
            spawnable.OnSpawned();
        }

        return instance;
    }

    public void Despawn(GameObject instance)
    {
        // 이 풀에서 꺼낸 활성 인스턴스가 아니면 무시한다
        if (instance == null || !_activeInstances.Remove(instance))
        {
            return;
        }

        // 반환 콜백을 부른다
        foreach (ISpawnable spawnable in _spawnablesByInstance[instance])
        {
            spawnable.OnDespawned();
        }

        // 비활성 보관소로 옮겨 대기열에 넣는다
        instance.transform.SetParent(_storage, false);
        _idleByPrefab[_prefabByInstance[instance]].Push(instance);
    }

    public void DespawnAll()
    {
        // OnDespawned 콜백이 다른 인스턴스를 반환해도 순회가 깨지지 않도록 복사본으로 돈다
        _despawnBuffer.Clear();
        _despawnBuffer.AddRange(_activeInstances);

        foreach (GameObject instance in _despawnBuffer)
        {
            // 밖에서 파괴된 인스턴스는 추적만 정리한다
            if (instance == null)
            {
                _activeInstances.Remove(instance);
                continue;
            }

            Despawn(instance);
        }

        _despawnBuffer.Clear();
    }

    // 이 풀이 만든 인스턴스인지 여부(대기 중인 것 포함)
    public bool Owns(GameObject instance)
    {
        return instance != null && _prefabByInstance.ContainsKey(instance);
    }

    private void EnsureInitialized()
    {
        if (_isInitialized)
        {
            return;
        }

        _isInitialized = true;

        // 꺼져 있는 보관소를 자식으로 만든다. 여기서 만든 인스턴스는 Awake·OnEnable이 처음 꺼낼 때까지 미뤄진다
        GameObject storage = new GameObject(StorageName);
        storage.SetActive(false);
        _storage = storage.transform;
        _storage.SetParent(transform, false);

        // 인스펙터 Entries를 등록하고 미리 만든다
        foreach (SpawnPoolEntry entry in _entries)
        {
            if (entry == null || entry.Prefab == null)
            {
                continue;
            }

            Register(entry.Prefab, entry.PrewarmCount);
        }
    }

    // 밖에서 파괴된 인스턴스는 건너뛰고 대기 중인 인스턴스를 꺼낸다
    private GameObject TakeIdle(GameObject prefab)
    {
        Stack<GameObject> idle = _idleByPrefab[prefab];
        while (idle.Count > 0)
        {
            GameObject instance = idle.Pop();
            if (instance != null)
            {
                return instance;
            }
        }

        return null;
    }

    private GameObject CreateInstance(GameObject prefab)
    {
        // 보관소 아래에 만들고 이름에서 (Clone)을 뗀다
        GameObject instance = Instantiate(prefab, _storage);
        instance.name = prefab.name;

        // 만든 수, 출신 프리팹, 콜백 대상을 기록한다
        _createdCountByPrefab[prefab]++;
        _prefabByInstance.Add(instance, prefab);
        _spawnablesByInstance.Add(instance, instance.GetComponentsInChildren<ISpawnable>(true));
        return instance;
    }
}
