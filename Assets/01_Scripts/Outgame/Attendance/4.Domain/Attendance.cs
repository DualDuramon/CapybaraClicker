using System;

// 출석 엔티티. 이번 바퀴에서 받은 칸 수와 마지막 수령 날짜를 들고 있고, 날짜 비교로 다음 칸을 받게 하며 같은 날과 미래 날짜는 막는다. 7칸 뒤에는 1칸으로 돌아간다. 시계는 모르고 오늘 날짜는 매개변수로 받는다.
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

    // 마지막 수령 날짜와 today.Date를 비교해 받을 수 있는지(Claimable), 이미 받았는지(ClaimedToday), 미래 날짜라 막혔는지(BlockedFutureDate) 판정한다.
    public AttendanceStatus GetStatus(DateTime today)
    {
        // 받은 기록이 없으면 받을 수 있다.
        if (!_lastClaimDate.HasValue)
        {
            return AttendanceStatus.Claimable;
        }

        // 마지막 수령 날짜가 오늘보다 미래면 막는다.
        if (_lastClaimDate.Value > today.Date)
        {
            return AttendanceStatus.BlockedFutureDate;
        }

        // 오늘 이미 받았으면 ClaimedToday, 과거면 빠진 날이 며칠이어도 받을 수 있다.
        return _lastClaimDate.Value == today.Date ? AttendanceStatus.ClaimedToday : AttendanceStatus.Claimable;
    }

    // 받을 수 있으면 칸을 채우고(7칸이었으면 1칸으로 돌아감) 마지막 날짜를 today.Date로 바꾼 뒤 true. 받을 수 없으면 아무것도 바꾸지 않고 false.
    public bool TryClaim(DateTime today)
    {
        // 받을 수 없는 상태면 아무것도 바꾸지 않는다.
        if (GetStatus(today) != AttendanceStatus.Claimable)
        {
            return false;
        }

        // 받을 칸 번호가 곧 새로 채워진 칸 수다(7칸이었으면 1칸으로 돌아간다).
        _claimedCount = GetNextDay(today);

        // 마지막 수령 날짜를 오늘로 바꾼다.
        _lastClaimDate = today.Date;
        return true;
    }

    // 받을 칸 번호(1~7). 7칸을 받은 상태면 당일이든 다음 날이든 1이다.
    public int GetNextDay(DateTime today)
    {
        // 한 바퀴를 다 받았으면 1칸으로 돌아가고, 아니면 받은 칸 다음 칸이다.
        return _claimedCount == DayCount ? 1 : _claimedCount + 1;
    }

    // 체크해 보일 칸 수. 7칸을 받은 다음 날부터는 새 바퀴라 0이다.
    public int GetCheckedCount(DateTime today)
    {
        // 7칸을 받았고 마지막 날짜가 오늘보다 과거면 체크를 모두 지운다.
        if (_claimedCount == DayCount && _lastClaimDate.Value < today.Date)
        {
            return 0;
        }

        // 그 밖에는 받은 칸 수만큼 체크해 보인다.
        return _claimedCount;
    }
}
