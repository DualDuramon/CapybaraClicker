using System;
using NUnit.Framework;

// 시스템 시계가 기기 로컬 시각을 돌려주는지 확인하는 테스트.
public class SystemClockTests
{
    [Test]
    public void 부른_시각은_호출_직전과_직후의_DateTime_Now_사이에_있다()
    {
        // 준비: 시스템 시계를 만든다.
        SystemClock clock = new SystemClock();

        // 실행: 호출 직전, 시계, 호출 직후의 시각을 차례로 읽는다.
        DateTime before = DateTime.Now;
        DateTime now = clock.Now;
        DateTime after = DateTime.Now;

        // 확인: 시계의 시각이 직전과 직후 사이에 있어야 한다.
        Assert.That(now, Is.GreaterThanOrEqualTo(before).And.LessThanOrEqualTo(after));
    }
}
