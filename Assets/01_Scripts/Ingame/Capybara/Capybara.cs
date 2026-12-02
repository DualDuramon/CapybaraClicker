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
        Debug.Log($"카피바라 hitted, damage : {damage}");
    }
}