// 오늘 날짜 기준 출석 판정 결과.
public enum AttendanceStatus
{
    Claimable,          // 오늘 받을 수 있음
    ClaimedToday,       // 오늘 이미 받음
    BlockedFutureDate   // 마지막 수령 날짜가 오늘보다 미래라 막힘 (규칙은 이슈 4)
}
