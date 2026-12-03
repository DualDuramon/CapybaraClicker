using DG.Tweening;
using UnityEngine;

// 카피바라를 직접 클릭했을 때 메인 카메라를 흔드는(DOShakePosition) 연출을 재생하는 클래스
public class CameraShakeFeedback : MonoBehaviour, IFeedback
{
    [Header("카메라 흔들기 (DOShakePosition)")]
    [SerializeField] private float _duration = 0.15f;
    [SerializeField] private float _strength = 0.15f;
    [SerializeField] private int _vibrato = 10;
    [SerializeField] private float _randomness = 90f;

    private Transform _cameraTransform;
    private Vector3 _originalPosition;

    private void Awake()
    {
        // 메인 카메라를 한 번 찾아 둔다. 없으면 이유를 남긴다
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("MainCamera 태그가 붙은 카메라를 찾지 못했다.", this);
            return;
        }

        // 카메라의 원래 위치를 기억해 둔다
        _cameraTransform = mainCamera.transform;
        _originalPosition = _cameraTransform.localPosition;
    }

    public void Play(ClickInfo info)
    {
        // 직접 클릭일 때만 흔든다. 자동 공격은 흔들지 않는다
        if (info.ClickType != ClickType.Manual)
        {
            return;
        }

        // 카메라를 못 찾은 채로는 진행하지 않는다
        if (_cameraTransform == null)
        {
            Debug.LogError("카메라가 없어 흔들기를 재생하지 못했다.", this);
            return;
        }

        // 재생 중이던 트윈을 끊고 카메라를 원래 위치로 되돌린다
        _cameraTransform.DOKill();
        _cameraTransform.localPosition = _originalPosition;

        // 2D 화면이라 x, y 방향으로만 흔든다
        _cameraTransform.DOShakePosition(_duration, new Vector3(_strength, _strength, 0f), _vibrato, _randomness);
    }
}
