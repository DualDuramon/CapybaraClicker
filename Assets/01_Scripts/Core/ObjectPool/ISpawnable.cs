// 풀에서 재사용되는 오브젝트가 스폰·반환될 때 상태를 초기화·정리하기 위한 콜백. Awake·Start는 처음 한 번만 불리므로 스폰마다 잡을 상태는 OnSpawned에서 다룬다
public interface ISpawnable
{
    // 풀에서 꺼내 활성화한 직후. 위치·회전은 이미 지정되어 있다
    void OnSpawned();

    // 풀로 돌아가 비활성화되기 직전
    void OnDespawned();
}
