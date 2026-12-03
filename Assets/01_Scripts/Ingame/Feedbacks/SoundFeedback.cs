using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SoundFeedback : MonoBehaviour, IFeedback
{
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private Vector2 _pitchRange;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
    }
    public void Play(ClickInfo info)
    {
        if (_pitchRange.x > _pitchRange.y)
        {
            float tempPitch = _pitchRange.x;
            _pitchRange.x = _pitchRange.y;
            _pitchRange.y = tempPitch;
        }

        _audioSource.pitch = Random.Range(_pitchRange.x, _pitchRange.y);
        _audioSource.Play();
    }
}
