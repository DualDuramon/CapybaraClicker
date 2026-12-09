// 오늘 날짜 기준 룰렛 판정 결과.
public enum RouletteStatus
{
    Spinnable,          // 오늘 남은 횟수가 있어 돌릴 수 있음
    NoSpinsLeft,        // 오늘 횟수를 다 씀
    BlockedFutureDate   // 마지막으로 돌린 날짜가 오늘보다 미래라 막힘
}
