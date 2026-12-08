using System;

// 출석 엔티티. 이번 바퀴에서 받은 칸 수와 마지막 수령 날짜를 들고 있고, 같은 날 두 번 받는 것을 막는다. 시계는 모르고 오늘 날짜는 매개변수로 받는다.
public class Attendance : IReadOnlyAttendance
{
    private const int DayCount = 7;

    private int _claimedCount;
    private DateTime? _lastClaimDate;

    public int ClaimedCount => _claimedCount;
    public DateTime? LastClaimDate => _lastClaimDate;

    // 받은 칸 수는 0~7이고, 0칸일 때만 날짜가 없다. 날짜는 .Date로 시·분을 버려 저장한다.
    public Attendance(int claimedCount, DateTime? lastClaimDate)
    {
        // 받은 칸 수는 0부터 한 바퀴인 7까지만 허용한다.
        if (claimedCount < 0 || claimedCount > DayCount)
        {
            throw new ArgumentOutOfRangeException(nameof(claimedCount), claimedCount, $"받은 칸 수는 0부터 {DayCount}까지여야 합니다.");
        }

        // 0칸인데 날짜가 있으면 앞뒤가 맞지 않는다.
        if (claimedCount == 0 && lastClaimDate.HasValue)
        {
            throw new ArgumentException("받은 칸 수가 0이면 마지막 수령 날짜가 없어야 합니다.", nameof(lastClaimDate));
        }

        // 1칸 이상인데 날짜가 없어도 앞뒤가 맞지 않는다.
        if (claimedCount > 0 && !lastClaimDate.HasValue)
        {
            throw new ArgumentException($"받은 칸 수가 {claimedCount}이면 마지막 수령 날짜가 있어야 합니다.", nameof(lastClaimDate));
        }

        // 날짜는 시·분을 버리고 저장한다.
        _claimedCount = claimedCount;
        _lastClaimDate = lastClaimDate?.Date;
    }

    // 오늘 받을 수 있는지(Claimable), 이미 받았는지(ClaimedToday) 판정한다. 날짜는 .Date로 비교한다.
    public AttendanceStatus GetStatus(DateTime today)
    {
        // 오늘 날짜와 같은 날에 받았으면 이미 받은 것이다.
        if (_lastClaimDate.HasValue && _lastClaimDate.Value == today.Date)
        {
            return AttendanceStatus.ClaimedToday;
        }

        // 그 밖에는 받을 수 있다. 지난 날과 미래 날짜의 판정은 이슈 4에서 정한다.
        return AttendanceStatus.Claimable;
    }

    // 오늘 받을 수 있으면 칸을 하나 채우고 마지막 날짜를 today.Date로 바꾼 뒤 true. 받을 수 없으면 아무것도 바꾸지 않고 false.
    public bool TryClaim(DateTime today)
    {
        // 받을 수 없는 상태면 아무것도 바꾸지 않는다.
        if (GetStatus(today) != AttendanceStatus.Claimable)
        {
            return false;
        }

        // 칸을 하나 채우고 마지막 수령 날짜를 오늘로 바꾼다.
        _claimedCount++;
        _lastClaimDate = today.Date;
        return true;
    }

    // 오늘 받을 칸 번호(1~7).
    public int GetNextDay(DateTime today)
    {
        // 받은 칸 다음 칸이 오늘 받을 칸이다.
        return _claimedCount + 1;
    }

    // 오늘 체크해 보일 칸 수.
    public int GetCheckedCount(DateTime today)
    {
        // 받은 칸 수만큼 체크해 보인다.
        return _claimedCount;
    }
}
