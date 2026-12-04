
using UnityEngine;
using UnityEngine.InputSystem;

//클릭하면 카피바라를 떄림
public class Clicker : MonoBehaviour
{
    private void Update()
    {
        HandleClick();
    }

    private void HandleClick()
    {
        Pointer pointer = Pointer.current;

        if (pointer == null || !pointer.press.wasReleasedThisFrame) //포인터가 null이거나 때졌나 확인
        {
            return;
        }

        //스크린 좌표계를 월드 좌표계로 변환
        Vector2 screenPosition = pointer.position.ReadValue();
        Vector2 worldPosition = Camera.main.ScreenToWorldPoint(screenPosition);

        //마우스 위치에 Collider2D가 중복(Overlap)된게 있나?
        Collider2D hitCollider = Physics2D.OverlapPoint(worldPosition);
        if (hitCollider == null) return;

        //capy바라 감지 및 UpgradeManager의 클릭 파워만큼 때리기. 누른 위치와 직접 클릭임을 클릭 정보에 담는다.
        if (hitCollider.TryGetComponent(out Capybara capybara))
        {
            capybara.Hit(new ClickInfo(UpgradeManager.Instance.ClickPower, worldPosition, ClickType.Manual));
        }
    }
}