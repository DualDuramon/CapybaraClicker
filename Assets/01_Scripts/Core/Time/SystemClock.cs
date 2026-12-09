using System;

// 기기 로컬 시각을 돌려주는 시계.
public class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}
