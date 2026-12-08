using System;
using UnityEngine;

// 출석 보상 테이블을 들고 화면에 보상을 내주는 매니저. 이 이슈에는 수령 상태가 없다.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    [SerializeField] private AttendanceRewardTableSO _rewardTable;

    // 테이블 연결을 확인하고 검사한다. UI의 Start보다 먼저 끝난다.
    protected override void Awake()
    {
        throw new NotImplementedException();
    }

    // n일차(1~7)의 보상.
    public Currency GetReward(int day)
    {
        throw new NotImplementedException();
    }
}
