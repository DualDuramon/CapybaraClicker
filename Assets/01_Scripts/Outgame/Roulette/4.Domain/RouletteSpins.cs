using System;

// 룰렛 사용 기록 엔티티. 마지막으로 돌린 날에 쓴 횟수와 그 날짜를 들고, 날짜 비교로 오늘 남은 횟수를 정한다. 시계는 모르고 오늘 날짜는 매개변수로 받는다.
public class RouletteSpins : IReadOnlyRouletteSpins
{
    public const int DailySpinCount = 3;

    private int _usedCount;
    private DateTime? _lastSpinDate;

    public int UsedCount => _usedCount;
    public DateTime? LastSpinDate => _lastSpinDate;

    // 쓴 횟수는 0~3이고, 0회일 때만 날짜가 없다. 날짜는 .Date로 시·분을 버려 저장한다.
    public RouletteSpins(int usedCount, DateTime? lastSpinDate)
    {
        // 쓴 횟수는 0부터 하루 횟수까지만 허용한다.
        if (usedCount < 0 || usedCount > DailySpinCount)
        {
            throw new ArgumentOutOfRangeException(nameof(usedCount), usedCount, $"쓴 횟수는 0부터 {DailySpinCount}까지여야 합니다.");
        }

        // 0회인데 날짜가 있으면 앞뒤가 맞지 않는다.
        if (usedCount == 0 && lastSpinDate.HasValue)
        {
            throw new ArgumentException("쓴 횟수가 0이면 마지막으로 돌린 날짜가 없어야 합니다.", nameof(lastSpinDate));
        }

        // 1회 이상인데 날짜가 없어도 앞뒤가 맞지 않는다.
        if (usedCount > 0 && !lastSpinDate.HasValue)
        {
            throw new ArgumentException($"쓴 횟수가 {usedCount}이면 마지막으로 돌린 날짜가 있어야 합니다.", nameof(lastSpinDate));
        }

        // 날짜는 시·분을 버리고 저장한다.
        _usedCount = usedCount;
        _lastSpinDate = lastSpinDate?.Date;
    }

    // 마지막 날짜가 오늘이면 3 - 쓴 횟수, 과거이거나 없으면 3, 미래면 0.
    public int GetRemaining(DateTime today)
    {
        // 돌린 기록이 없으면 하루 횟수를 모두 쓸 수 있다.
        if (!_lastSpinDate.HasValue)
        {
            return DailySpinCount;
        }

        // 마지막 날짜가 미래면 그 날짜가 지날 때까지 막는다.
        if (_lastSpinDate.Value > today.Date)
        {
            return 0;
        }

        // 오늘 돌렸으면 쓴 만큼 빼고, 과거면 쓰지 않은 횟수는 넘어가지 않고 새로 채운다.
        return _lastSpinDate.Value == today.Date ? DailySpinCount - _usedCount : DailySpinCount;
    }

    // 미래 날짜면 BlockedFutureDate, 남은 횟수가 있으면 Spinnable, 없으면 NoSpinsLeft.
    public RouletteStatus GetStatus(DateTime today)
    {
        // 마지막 날짜가 미래면 막는다.
        if (_lastSpinDate.HasValue && _lastSpinDate.Value > today.Date)
        {
            return RouletteStatus.BlockedFutureDate;
        }

        // 남은 횟수로 판정한다.
        return GetRemaining(today) > 0 ? RouletteStatus.Spinnable : RouletteStatus.NoSpinsLeft;
    }

    // 돌릴 수 있으면 횟수를 1 올리고(날짜가 바뀌었으면 0으로 돌린 뒤) 마지막 날짜를 today.Date로 바꾼 뒤 true. 돌릴 수 없으면 아무것도 바꾸지 않고 false.
    public bool TryConsume(DateTime today)
    {
        // 돌릴 수 없는 상태면 아무것도 바꾸지 않는다.
        if (GetStatus(today) != RouletteStatus.Spinnable)
        {
            return false;
        }

        // 날짜가 바뀌었으면 쓴 횟수를 0으로 돌린다.
        if (!_lastSpinDate.HasValue || _lastSpinDate.Value != today.Date)
        {
            _usedCount = 0;
        }

        // 한 번 쓰고 마지막 날짜를 오늘로 바꾼다.
        _usedCount++;
        _lastSpinDate = today.Date;
        return true;
    }
}
