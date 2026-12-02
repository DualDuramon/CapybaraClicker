using UnityEngine;

//MonoBehaviour를 싱글톤으로 만들어주는 베이스 클래스. 상속받으면 T.Instance로 접근할 수 있다.
public abstract class SingletonBehaviour<T> : MonoBehaviour where T : SingletonBehaviour<T>
{
    private static T _instance;

    public static T Instance
    {
        get
        {
            return _instance;
        }
    }

    //하위 클래스에서 Awake를 override하면 base.Awake()를 반드시 먼저 호출해야 한다.
    protected virtual void Awake()
    {
        //이미 다른 인스턴스가 있으면 중복이므로 스스로 파괴한다.
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        //첫 인스턴스를 등록한다.
        _instance = (T)this;
    }
}
