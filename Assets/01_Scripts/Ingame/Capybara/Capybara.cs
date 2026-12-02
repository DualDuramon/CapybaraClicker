using UnityEngine;

//Click시 Capybara가 Hitted되게
public class Capybara : MonoBehaviour
{
    //capybara 를 때리는 방법
    //1. 사용자 : 마우스 클릭
    //2. 오리 : Auto 클릭
    //3. Spacebar : ~~ 클릭
    //이 모든 것은 상호작용에 의해서 

    public void Hit(double damage)
    {
        //맞았음을 로그로 남긴다.
        Debug.Log($"카피바라 hitted, damage : {damage}");

        //때린 대미지만큼 골드를 얻는다. 잘못된 값이면 경고만 남긴다.
        if (!GameManager.Instance.TryAddGold(damage))
        {
            Debug.LogWarning($"골드를 더하지 못했다. damage : {damage}");
        }
    }
}