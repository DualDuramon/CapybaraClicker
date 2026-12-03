using System;
using UnityEngine;

// 풀 인스펙터에 등록하는 프리팹과 미리 만들어 둘 개수
[Serializable]
public class SpawnPoolEntry
{
    [Tooltip("이 풀에서 관리할 프리팹")]
    [SerializeField] private GameObject _prefab;

    [Tooltip("씬 시작 시 미리 만들어 둘 인스턴스 수")]
    [Min(0)]
    [SerializeField] private int _prewarmCount;

    public GameObject Prefab => _prefab;
    public int PrewarmCount => _prewarmCount;
}
