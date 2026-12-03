using UnityEngine;

// 프리팹별로 인스턴스를 모아 두고 재사용하는 풀. 종류(SpawnCategory)마다 하나씩 둔다
public interface ISpawnPool
{
    // 이 풀의 종류
    SpawnCategory Category { get; }

    // 이 풀에 등록된 프리팹인지 여부
    bool Contains(GameObject prefab);

    // 프리팹을 등록하고 인스턴스가 prewarmCount개가 될 때까지 미리 만든다. 이미 등록돼 있으면 부족한 수만 채운다
    void Register(GameObject prefab, int prewarmCount);

    // 등록된 프리팹의 인스턴스를 꺼내 지정한 위치·회전으로 활성화한다
    GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation);

    // 이 풀에서 꺼낸 인스턴스를 돌려받는다. 이미 돌아온 인스턴스면 무시한다
    void Despawn(GameObject instance);

    // 현재 꺼내져 있는 인스턴스를 모두 돌려받는다
    void DespawnAll();
}
