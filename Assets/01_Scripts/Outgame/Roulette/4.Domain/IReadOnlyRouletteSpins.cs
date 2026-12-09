using System;

// 룰렛 사용 기록을 읽기만 하는 약속. UI와 유스케이스는 이 약속으로만 기록을 받아 직접 바꾸지 못한다. 차감은 RouletteManager.TryConsume으로만 한다.
public interface IReadOnlyRouletteSpins
{
    // 마지막으로 돌린 날에 쓴 횟수(0~3).
    int UsedCount { get; }

    // 마지막으로 돌린 날짜(시·분 없음). 한 번도 돌리지 않았으면 null.
    DateTime? LastSpinDate { get; }

    // 오늘 남은 횟수(0~3).
    int GetRemaining(DateTime today);

    // 오늘 날짜 기준 판정.
    RouletteStatus GetStatus(DateTime today);
}
