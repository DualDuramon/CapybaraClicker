using System.Collections.Generic;
using UnityEngine;

// 서버 테이블을 받지 못했을 때 대신 쓸 1~7일차 출석 보상 기획 값을 들고 있는 ScriptableObject.
[CreateAssetMenu(fileName = "AttendanceRewardTable", menuName = "Capybara/Attendance Reward Table")]
public class AttendanceRewardTableSO : ScriptableObject
{
    [SerializeField] private List<AttendanceReward> _rewards = new List<AttendanceReward>();

    // Inspector에서 넣은 보상 목록. 검증은 AttendanceRewardTable이 맡는다.
    public IReadOnlyList<AttendanceReward> Rewards => _rewards;
}
