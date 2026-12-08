using System;

// 출석을 읽기만 하는 약속. UI와 유스케이스는 이 약속으로만 출석을 받아 직접 바꾸지 못한다. 수령은 AttendanceManager.TryClaim으로만 한다.
public interface IReadOnlyAttendance
{
    // 이번 바퀴에서 받은 칸 수(0~7).
    int ClaimedCount { get; }

    // 마지막으로 받은 날짜(시·분 없음). 한 번도 받지 않았으면 null.
    DateTime? LastClaimDate { get; }

    // 오늘 날짜 기준 판정.
    AttendanceStatus GetStatus(DateTime today);

    // 오늘 받을 칸 번호(1~7). 받을 수 있는 날(Claimable)의 값만 이 이슈에서 정한다.
    int GetNextDay(DateTime today);

    // 오늘 체크해 보일 칸 수.
    int GetCheckedCount(DateTime today);
}
