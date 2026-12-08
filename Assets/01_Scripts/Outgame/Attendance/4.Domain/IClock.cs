using System;

// 현재 시각을 알려 주는 약속. 테스트용 날짜 주입이나 서버 시각 교체를 위해 둔다.
public interface IClock
{
    DateTime Now { get; }
}
