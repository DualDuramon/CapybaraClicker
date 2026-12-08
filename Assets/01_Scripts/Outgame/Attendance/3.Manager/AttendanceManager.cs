using System;
using UnityEngine;

// 출석 보상 테이블과 출석 상태를 들고, 수령에 성공하면 이벤트로 알리는 매니저.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    [SerializeField] private AttendanceRewardTableSO _rewardTable;

    private IClock _clock;
    private Attendance _attendance;

    // 시계가 알려 주는 오늘 날짜(시·분 없음).
    private DateTime Today => _clock.Now.Date;

    // 출석이 바뀌면 알린다. UI는 이 이벤트를 구독하고, 매니저는 UI를 모른다.
    public event Action<IReadOnlyAttendance> OnAttendanceChanged;

    // 테이블 연결을 확인·검사하고 시계와 출석 상태를 만든다. UI의 Start보다 먼저 끝난다.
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

        // 시계와 출석 상태(0칸, 날짜 없음)를 만든다. 저장은 이슈 3에서 붙인다.
        _clock = new SystemClock();
        _attendance = new Attendance(0, null);
    }

    // n일차(1~7)의 보상.
    public Currency GetReward(int day)
    {
        // 일차 범위 검사와 읽기는 테이블에 맡긴다.
        return _rewardTable.GetReward(day);
    }

    // 읽기 전용 출석.
    public IReadOnlyAttendance Get()
    {
        // 원본을 내주지 않고 읽기 전용 약속으로만 내준다.
        return _attendance;
    }

    // 지금 시각 기준 판정.
    public AttendanceStatus GetStatus()
    {
        // 시계의 오늘 날짜로 판정한다.
        return _attendance.GetStatus(Today);
    }

    // 지금 시각 기준 받을 칸.
    public int GetNextDay()
    {
        // 시계의 오늘 날짜로 받을 칸을 구한다.
        return _attendance.GetNextDay(Today);
    }

    // 지금 시각 기준 체크 칸 수.
    public int GetCheckedCount()
    {
        // 시계의 오늘 날짜로 체크 칸 수를 구한다.
        return _attendance.GetCheckedCount(Today);
    }

    // 지금 시각으로 수령을 기록한다. 받을 수 없으면 false이고 알리지 않는다. 성공하면 OnAttendanceChanged를 일으킨다.
    public bool TryClaim()
    {
        // 누른 시점의 날짜로 수령을 시도하고, 받을 수 없으면 알리지 않고 끝낸다.
        if (!_attendance.TryClaim(Today))
        {
            return false;
        }

        // 바뀐 출석을 UI에 알린다.
        OnAttendanceChanged?.Invoke(_attendance);
        return true;
    }
}
