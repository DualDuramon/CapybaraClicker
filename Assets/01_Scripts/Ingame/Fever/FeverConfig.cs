using UnityEngine;
// Inspector에서 받는 피버 기획 값을 검증한다.
[CreateAssetMenu(fileName = "FeverConfig", menuName = "Game/Fever Config")]
public sealed class FeverConfig : ScriptableObject
{
    [SerializeField] private int _requiredHits;
    [SerializeField] private double _durationSeconds;
    [SerializeField] private double _damageMultiplier;
    public int RequiredHits => _requiredHits;
    public double DurationSeconds => _durationSeconds;
    public double DamageMultiplier => _damageMultiplier;
    public bool IsValid => _requiredHits > 0 && _durationSeconds > 0 && !double.IsInfinity(_durationSeconds)
        && _damageMultiplier > 1 && !double.IsInfinity(_damageMultiplier);
    private void OnValidate()
    {
        // 잘못 입력한 설정을 알린다.
        if (!IsValid) Debug.LogWarning("피버 설정이 유효하지 않습니다.", this);
    }
}