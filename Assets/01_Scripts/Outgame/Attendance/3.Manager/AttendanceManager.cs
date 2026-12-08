using System;
using UnityEngine;

// 출석 보상 테이블을 들고 화면에 보상을 내주는 매니저. 이 이슈에는 수령 상태가 없다.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    [SerializeField] private AttendanceRewardTableSO _rewardTable;

    // 테이블 연결을 확인하고 검사한다. UI의 Start보다 먼저 끝난다.
    protected override void Awake()
    {
        base.Awake();

        // 중복 인스턴스라 파괴되는 중이면 검사하지 않는다.
        if (Instance != this)
        {
            return;
        }

        // 테이블이 연결되지 않았으면 보상을 줄 수 없다.
        if (_rewardTable == null)
        {
            throw new InvalidOperationException("AttendanceManager에 AttendanceRewardTableSO가 연결되지 않았습니다.");
        }

        // 테이블이 출석 규칙에 맞는지 검사한다. 잘못된 값은 화면에 나오기 전에 예외로 드러난다.
        _rewardTable.Validate();
    }

    // n일차(1~7)의 보상.
    public Currency GetReward(int day)
    {
        // 일차 범위 검사와 읽기는 테이블에 맡긴다.
        return _rewardTable.GetReward(day);
    }
}
