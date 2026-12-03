using UnityEngine;

//일정 간격마다 카피바라를 자동으로 때린다.
public class AutoClicker : MonoBehaviour
{
    [SerializeField] private float _interval = 1f;
    private Capybara _capybara;
    private float _elapsed;

    private void Awake()
    {
        _capybara = FindAnyObjectByType<Capybara>();
    }

    private void Update()
    {
        //자동 공격 처리를 맡긴다.
        HandleAutoClick();
    }

    //시간을 누적하다가 간격이 차면 카피바라를 한 번 때린다.
    private void HandleAutoClick()
    {
        if (_capybara == null) return; //조기리턴 : 왠만하만 조기리턴문을 넣어줘라. 왜냐면 함수마다 규칙이 있기 때문에..

        //경과 시간을 누적한다.
        _elapsed += Time.deltaTime;

        if (_elapsed < _interval)
        {
            return;
        }

        //타이머를 초기화하고 GameManager의 자동 클릭 파워만큼 카피바라를 때린다. 맞은 위치는 카피바라 위치로 둔다.
        _elapsed = 0f;
        _capybara.Hit(new ClickInfo(GameManager.Instance.AutoClickPower, _capybara.transform.position, ClickType.Auto));
    }
}