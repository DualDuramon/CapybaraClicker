using UnityEngine;

// 자식의 IFeedback 연출을 모아 두었다가 한꺼번에 재생하는 클래스
public class FeedbackContainer : MonoBehaviour
{
    private IFeedback[] _feedbacks;

    private void Awake()
    {
        // 자신과 자식에 붙은 연출을 모두 찾아 둔다
        _feedbacks = GetComponentsInChildren<IFeedback>();
    }

    public void Play(ClickInfo info)
    {
        // 모아 둔 연출에 클릭 정보를 넘기며 차례로 재생한다
        foreach (IFeedback feedback in _feedbacks)
        {
            feedback.Play(info);
        }
    }
}
