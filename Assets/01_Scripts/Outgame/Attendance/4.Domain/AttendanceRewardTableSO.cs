using System;
using System.Collections.Generic;
using UnityEngine;

// 1~7일차 출석 보상을 들고 있는 ScriptableObject. Create 메뉴에서 에셋을 만들고 Inspector에서 채운다.
[CreateAssetMenu(fileName = "AttendanceRewardTable", menuName = "Capybara/Attendance Reward Table")]
public class AttendanceRewardTableSO : ScriptableObject
{
    private const int DayCount = 7;

    [SerializeField] private List<AttendanceReward> _rewards = new List<AttendanceReward>();

    public IReadOnlyList<AttendanceReward> Rewards => throw new NotImplementedException();

    // 테이블이 출석 규칙(7줄, 골드·젬만, 양은 0보다 큰 유한한 수)에 맞는지 검사한다.
    public void Validate()
    {
        throw new NotImplementedException();
    }

    // n일차(1~7)의 보상을 재화 값으로 돌려준다.
    public Currency GetReward(int day)
    {
        throw new NotImplementedException();
    }
}
