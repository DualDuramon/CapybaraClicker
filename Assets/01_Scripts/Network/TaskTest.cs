using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class TaskTest : MonoBehaviour
{
    private void Start()
    {
    }

    private IEnumerator MakeCoffee_Coroutine()
    {
        long sum = 0;
        for (long i = 0; i < 1000; i++)
        {
            sum += i;
        }

        yield return new WaitForSeconds(2f);

        Debug.Log("2.커피 완료");
        Debug.Log("3. 다음 손님 받기");
    }

    private void MakeCoffee()
    {
        long sum = 0;
        for (long i = 0; i < 50000000000; i++)
        {
            sum += i;
        }
    }


    public Transform Cube;

    private void Update()
    {
        Cube.Rotate(new Vector3(0, 0, 90 * Time.deltaTime));

        if (Pointer.current.press.wasReleasedThisFrame)
        {
            //MakeCoffee(); 동기 : 이 작업이 완료되어야 아래가 진행
            //              비동기 : 작업이 완료되지 않아도 진행
            Debug.Log("1. 주문받기");
            StartCoroutine(MakeCoffee_Coroutine());

            //코루틴은 유니티에서 지원하는 비동기 함수 실행 방식
            //1. 여러 프레임에 걸쳐 뭐가를 연출할 때 (지금까지의 사용 이유)
            //2. 시간이 오래 걸리는 작업이 끝날 때까지 게임을 멈추지 않기 위해
            //      - 시간복잡도가 높은 연산(반복문이 많다)
            //      - 씬 전환 같은 리소스 로딩
            //      - IO 작업(파일 입출력)
            //      - 네트워크 통신(인증, 데이터, 로직 등등)

            //코루틴의 한계
            //1. 함수의 결과값을 반환받을 수 없음. (그래서 대안으로 콜백 함수를 사용함.)
            //2. 콜백 지옥이 생긴다. -> 실행이 복잡해진다.
        }
    }
}