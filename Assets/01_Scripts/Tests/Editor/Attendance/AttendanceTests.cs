using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;

// 출석 엔티티가 정해 둔 규칙(생성 검사, 오늘 판정, 같은 날 중복 수령 막기, 체크 칸 수)을 지키는지 확인하는 테스트.
public class AttendanceTests
{
    private static readonly DateTime Today = new DateTime(2026, 12, 8);

    // 생성자를 거치지 않고 원하는 상태의 출석을 만든다. 준비 단계에서 구현 전 생성자를 부르지 않으려고 리플렉션으로 필드를 채운다.
    private static Attendance CreateAttendance(int claimedCount, DateTime? lastClaimDate)
    {
        Attendance attendance = (Attendance)RuntimeHelpers.GetUninitializedObject(typeof(Attendance));
        BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(Attendance).GetField("_claimedCount", flags).SetValue(attendance, claimedCount);
        typeof(Attendance).GetField("_lastClaimDate", flags).SetValue(attendance, lastClaimDate);
        return attendance;
    }

    // 기준 상태(1칸, 2026-12-08)의 출석을 만든다.
    private static Attendance CreateClaimedOnce()
    {
        return CreateAttendance(1, Today);
    }

    [Test]
    public void _3칸_2026_12_08로_만들면_ClaimedCount는_3이다()
    {
        // 준비: 3칸, 2026-12-08을 생성자에 줄 값으로 정한다.
        // 실행: 출석을 만든다.
        Attendance attendance = new Attendance(3, Today);

        // 확인: 받은 칸 수가 3이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(3));
    }

    [Test]
    public void _3칸_2026_12_08로_만들면_LastClaimDate는_2026_12_08이다()
    {
        // 준비: 3칸, 2026-12-08을 생성자에 줄 값으로 정한다.
        // 실행: 출석을 만든다.
        Attendance attendance = new Attendance(3, Today);

        // 확인: 마지막 수령 날짜가 2026-12-08이어야 한다.
        Assert.That(attendance.LastClaimDate, Is.EqualTo(Today));
    }

    [Test]
    public void _0칸_날짜_없음으로_만들면_LastClaimDate는_null이다()
    {
        // 준비: 0칸, 날짜 없음을 생성자에 줄 값으로 정한다.
        // 실행: 출석을 만든다.
        Attendance attendance = new Attendance(0, null);

        // 확인: 마지막 수령 날짜가 null이어야 한다.
        Assert.That(attendance.LastClaimDate, Is.Null);
    }

    [Test]
    public void _0칸_날짜_없음에서_2026_12_08로_물으면_Claimable이다()
    {
        // 준비: 0칸, 날짜 없음인 출석을 만든다.
        Attendance attendance = CreateAttendance(0, null);

        // 실행: 2026-12-08로 판정을 묻는다.
        AttendanceStatus status = attendance.GetStatus(Today);

        // 확인: 받을 수 있는 상태여야 한다.
        Assert.That(status, Is.EqualTo(AttendanceStatus.Claimable));
    }

    [Test]
    public void _0칸_날짜_없음에서_2026_12_08로_물으면_받을_칸은_1이다()
    {
        // 준비: 0칸, 날짜 없음인 출석을 만든다.
        Attendance attendance = CreateAttendance(0, null);

        // 실행: 2026-12-08로 받을 칸을 묻는다.
        int nextDay = attendance.GetNextDay(Today);

        // 확인: 1일차여야 한다.
        Assert.That(nextDay, Is.EqualTo(1));
    }

    [Test]
    public void _0칸_날짜_없음에서_2026_12_08로_TryClaim하면_true를_돌려준다()
    {
        // 준비: 0칸, 날짜 없음인 출석을 만든다.
        Attendance attendance = CreateAttendance(0, null);

        // 실행: 2026-12-08로 수령한다.
        bool result = attendance.TryClaim(Today);

        // 확인: true여야 한다.
        Assert.That(result, Is.True);
    }

    [Test]
    public void _0칸_날짜_없음에서_2026_12_08로_TryClaim하면_ClaimedCount는_1이_된다()
    {
        // 준비: 0칸, 날짜 없음인 출석을 만든다.
        Attendance attendance = CreateAttendance(0, null);

        // 실행: 2026-12-08로 수령한다.
        attendance.TryClaim(Today);

        // 확인: 받은 칸 수가 1이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void _0칸_날짜_없음에서_2026_12_08로_TryClaim하면_LastClaimDate는_2026_12_08이_된다()
    {
        // 준비: 0칸, 날짜 없음인 출석을 만든다.
        Attendance attendance = CreateAttendance(0, null);

        // 실행: 2026-12-08로 수령한다.
        attendance.TryClaim(Today);

        // 확인: 마지막 수령 날짜가 2026-12-08이어야 한다.
        Assert.That(attendance.LastClaimDate, Is.EqualTo(Today));
    }

    [Test]
    public void _0칸_날짜_없음에서_TryClaim한_뒤_같은_날로_물으면_ClaimedToday다()
    {
        // 준비: 0칸, 날짜 없음인 출석을 만든다.
        Attendance attendance = CreateAttendance(0, null);

        // 실행: 2026-12-08로 수령한 뒤 같은 날로 판정을 묻는다.
        attendance.TryClaim(Today);
        AttendanceStatus status = attendance.GetStatus(Today);

        // 확인: 오늘 이미 받은 상태여야 한다.
        Assert.That(status, Is.EqualTo(AttendanceStatus.ClaimedToday));
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에서_같은_날로_물으면_ClaimedToday다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = CreateClaimedOnce();

        // 실행: 같은 날로 판정을 묻는다.
        AttendanceStatus status = attendance.GetStatus(Today);

        // 확인: 오늘 이미 받은 상태여야 한다.
        Assert.That(status, Is.EqualTo(AttendanceStatus.ClaimedToday));
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에서_같은_날로_물으면_체크_칸_수는_1이다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = CreateClaimedOnce();

        // 실행: 같은 날로 체크 칸 수를 묻는다.
        int checkedCount = attendance.GetCheckedCount(Today);

        // 확인: 1이어야 한다.
        Assert.That(checkedCount, Is.EqualTo(1));
    }

    [Test]
    public void _0칸_날짜_없음으로_만들면_예외_없이_ClaimedCount는_0이다()
    {
        // 준비: 받은 칸 수의 아래 끝인 0칸, 날짜 없음을 정한다.
        // 실행: 출석을 만든다.
        Attendance attendance = new Attendance(0, null);

        // 확인: 예외 없이 받은 칸 수가 0이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(0));
    }

    [Test]
    public void _7칸_2026_12_08로_만들면_예외_없이_ClaimedCount는_7이다()
    {
        // 준비: 받은 칸 수의 위 끝인 7칸, 2026-12-08을 정한다.
        // 실행: 출석을 만든다.
        Attendance attendance = new Attendance(7, Today);

        // 확인: 예외 없이 받은 칸 수가 7이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(7));
    }

    [Test]
    public void _0칸_날짜_없음에서_2026_12_08로_물으면_체크_칸_수는_0이다()
    {
        // 준비: 0칸, 날짜 없음인 출석을 만든다.
        Attendance attendance = CreateAttendance(0, null);

        // 실행: 2026-12-08로 체크 칸 수를 묻는다.
        int checkedCount = attendance.GetCheckedCount(Today);

        // 확인: 0이어야 한다.
        Assert.That(checkedCount, Is.EqualTo(0));
    }

    [Test]
    public void _0칸_날짜_없음에서_2026_12_08_15시_30분으로_TryClaim하면_LastClaimDate는_시_분_없는_2026_12_08이다()
    {
        // 준비: 0칸, 날짜 없음인 출석을 만든다.
        Attendance attendance = CreateAttendance(0, null);

        // 실행: 2026-12-08 15:30으로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 8, 15, 30, 0));

        // 확인: 마지막 수령 날짜가 시·분 없는 2026-12-08이어야 한다.
        Assert.That(attendance.LastClaimDate, Is.EqualTo(new DateTime(2026, 12, 8)));
    }

    [Test]
    public void _2026_12_08_00시에_1칸을_받은_출석에서_23시_59분으로_물으면_ClaimedToday다()
    {
        // 준비: 2026-12-08 00:00에 1칸을 받은 출석을 만든다.
        Attendance attendance = CreateAttendance(1, new DateTime(2026, 12, 8, 0, 0, 0));

        // 실행: 2026-12-08 23:59로 판정을 묻는다.
        AttendanceStatus status = attendance.GetStatus(new DateTime(2026, 12, 8, 23, 59, 0));

        // 확인: 같은 날이므로 오늘 이미 받은 상태여야 한다.
        Assert.That(status, Is.EqualTo(AttendanceStatus.ClaimedToday));
    }

    [Test]
    public void 받은_칸_수가_마이너스1이면_만들_수_없다()
    {
        // 준비: 범위 밖인 -1칸을 정한다.
        // 실행·확인: 만들면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(-1, null));
    }

    [Test]
    public void 받은_칸_수가_8이면_만들_수_없다()
    {
        // 준비: 범위 밖인 8칸을 정한다.
        // 실행·확인: 만들면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(8, Today));
    }

    [Test]
    public void 받은_칸_수가_0인데_날짜가_2026_12_08이면_만들_수_없다()
    {
        // 준비: 0칸인데 날짜가 있는 값을 정한다.
        // 실행·확인: 만들면 인자 예외가 나야 한다.
        Assert.Throws<ArgumentException>(() => new Attendance(0, Today));
    }

    [Test]
    public void 받은_칸_수가_1인데_날짜가_null이면_만들_수_없다()
    {
        // 준비: 1칸인데 날짜가 없는 값을 정한다.
        // 실행·확인: 만들면 인자 예외가 나야 한다.
        Assert.Throws<ArgumentException>(() => new Attendance(1, null));
    }

    [Test]
    public void 받은_칸_수가_7인데_날짜가_null이면_만들_수_없다()
    {
        // 준비: 7칸인데 날짜가 없는 값을 정한다.
        // 실행·확인: 만들면 인자 예외가 나야 한다.
        Assert.Throws<ArgumentException>(() => new Attendance(7, null));
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에_같은_날_다시_TryClaim하면_false를_돌려준다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = CreateClaimedOnce();

        // 실행: 같은 날 다시 수령한다.
        bool result = attendance.TryClaim(Today);

        // 확인: false여야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에_같은_날_다시_TryClaim한_뒤_ClaimedCount는_1_그대로다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = CreateClaimedOnce();

        // 실행: 같은 날 다시 수령한다.
        attendance.TryClaim(Today);

        // 확인: 받은 칸 수가 그대로 1이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에_같은_날_다시_TryClaim한_뒤_LastClaimDate는_2026_12_08_그대로다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = CreateClaimedOnce();

        // 실행: 같은 날 다시 수령한다.
        attendance.TryClaim(Today);

        // 확인: 마지막 수령 날짜가 그대로 2026-12-08이어야 한다.
        Assert.That(attendance.LastClaimDate, Is.EqualTo(Today));
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에_2026_12_09로_TryClaim하면_true를_돌려준다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 수령한다.
        bool result = attendance.TryClaim(new DateTime(2026, 12, 9));

        // 확인: true여야 한다.
        Assert.That(result, Is.True);
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에_2026_12_09로_TryClaim하면_ClaimedCount는_2가_된다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 9));

        // 확인: 받은 칸 수가 2여야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(2));
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에_2026_12_09로_TryClaim하면_LastClaimDate는_2026_12_09가_된다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 9));

        // 확인: 마지막 수령 날짜가 2026-12-09여야 한다.
        Assert.That(attendance.LastClaimDate, Is.EqualTo(new DateTime(2026, 12, 9)));
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에서_2026_12_09로_물으면_받을_칸은_2다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 받을 칸을 묻는다.
        int nextDay = attendance.GetNextDay(new DateTime(2026, 12, 9));

        // 확인: 2일차여야 한다.
        Assert.That(nextDay, Is.EqualTo(2));
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에서_2026_12_09로_물으면_체크_칸_수는_1이다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 체크 칸 수를 묻는다.
        int checkedCount = attendance.GetCheckedCount(new DateTime(2026, 12, 9));

        // 확인: 1이어야 한다.
        Assert.That(checkedCount, Is.EqualTo(1));
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에_2026_12_12로_TryClaim하면_ClaimedCount는_2가_된다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 8));

        // 실행: 3일 빠진 2026-12-12로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 12));

        // 확인: 받은 칸 수가 2여야 한다(건너뛰거나 1로 돌아가지 않는다).
        Assert.That(attendance.ClaimedCount, Is.EqualTo(2));
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에_2026_12_12로_TryClaim하면_LastClaimDate는_2026_12_12가_된다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 8));

        // 실행: 2026-12-12로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 12));

        // 확인: 마지막 수령 날짜가 2026-12-12여야 한다.
        Assert.That(attendance.LastClaimDate, Is.EqualTo(new DateTime(2026, 12, 12)));
    }

    [Test]
    public void _2026_12_08에_1칸을_받은_출석에서_2026_12_12로_물으면_Claimable이다()
    {
        // 준비: 2026-12-08에 1칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 8));

        // 실행: 2026-12-12로 판정을 묻는다.
        AttendanceStatus status = attendance.GetStatus(new DateTime(2026, 12, 12));

        // 확인: 빠진 날이 며칠이어도 받을 수 있는 상태여야 한다.
        Assert.That(status, Is.EqualTo(AttendanceStatus.Claimable));
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에서_2026_12_09로_물으면_Claimable이다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 판정을 묻는다.
        AttendanceStatus status = attendance.GetStatus(new DateTime(2026, 12, 9));

        // 확인: 받을 수 있는 상태여야 한다.
        Assert.That(status, Is.EqualTo(AttendanceStatus.Claimable));
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에서_2026_12_09로_물으면_체크_칸_수는_0이다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 체크 칸 수를 묻는다.
        int checkedCount = attendance.GetCheckedCount(new DateTime(2026, 12, 9));

        // 확인: 새 바퀴이므로 0이어야 한다.
        Assert.That(checkedCount, Is.EqualTo(0));
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에서_2026_12_09로_물으면_받을_칸은_1이다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 받을 칸을 묻는다.
        int nextDay = attendance.GetNextDay(new DateTime(2026, 12, 9));

        // 확인: 1일차여야 한다.
        Assert.That(nextDay, Is.EqualTo(1));
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에_2026_12_09로_TryClaim하면_true를_돌려준다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 수령한다.
        bool result = attendance.TryClaim(new DateTime(2026, 12, 9));

        // 확인: true여야 한다.
        Assert.That(result, Is.True);
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에_2026_12_09로_TryClaim하면_ClaimedCount는_1이_된다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 9));

        // 확인: 새 바퀴의 1칸이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에_2026_12_09로_TryClaim하면_LastClaimDate는_2026_12_09가_된다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 9));

        // 확인: 마지막 수령 날짜가 2026-12-09여야 한다.
        Assert.That(attendance.LastClaimDate, Is.EqualTo(new DateTime(2026, 12, 9)));
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에서_같은_날로_물으면_체크_칸_수는_7이다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 같은 날로 체크 칸 수를 묻는다.
        int checkedCount = attendance.GetCheckedCount(new DateTime(2026, 12, 8));

        // 확인: 7이어야 한다.
        Assert.That(checkedCount, Is.EqualTo(7));
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에_2026_12_09로_TryClaim한_뒤_같은_날로_물으면_체크_칸_수는_1이다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 수령한 뒤 같은 날로 체크 칸 수를 묻는다.
        attendance.TryClaim(new DateTime(2026, 12, 9));
        int checkedCount = attendance.GetCheckedCount(new DateTime(2026, 12, 9));

        // 확인: 1이어야 한다.
        Assert.That(checkedCount, Is.EqualTo(1));
    }

    [Test]
    public void _2026_12_08_23시_59분에_1칸을_받은_출석에서_2026_12_09_00시_01분으로_물으면_Claimable이다()
    {
        // 준비: 2026-12-08 23:59에 1칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 8, 23, 59, 0));

        // 실행: 자정 직후인 2026-12-09 00:01로 판정을 묻는다.
        AttendanceStatus status = attendance.GetStatus(new DateTime(2026, 12, 9, 0, 1, 0));

        // 확인: 날짜가 바뀌었으므로 받을 수 있는 상태여야 한다.
        Assert.That(status, Is.EqualTo(AttendanceStatus.Claimable));
    }

    [Test]
    public void _2026_12_08_23시_59분에_7칸을_받은_출석에서_2026_12_09_00시_01분으로_물으면_체크_칸_수는_0이다()
    {
        // 준비: 2026-12-08 23:59에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8, 23, 59, 0));

        // 실행: 자정 직후인 2026-12-09 00:01로 체크 칸 수를 묻는다.
        int checkedCount = attendance.GetCheckedCount(new DateTime(2026, 12, 9, 0, 1, 0));

        // 확인: 새 바퀴이므로 0이어야 한다.
        Assert.That(checkedCount, Is.EqualTo(0));
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에서_같은_날로_물으면_ClaimedToday다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 같은 날로 판정을 묻는다.
        AttendanceStatus status = attendance.GetStatus(new DateTime(2026, 12, 8));

        // 확인: 오늘 이미 받은 상태여야 한다.
        Assert.That(status, Is.EqualTo(AttendanceStatus.ClaimedToday));
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에서_같은_날로_물으면_받을_칸은_1이다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 같은 날로 받을 칸을 묻는다.
        int nextDay = attendance.GetNextDay(new DateTime(2026, 12, 8));

        // 확인: 8이 아니라 1이어야 한다(받을 칸 번호는 1~7을 벗어나지 않는다).
        Assert.That(nextDay, Is.EqualTo(1));
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에_같은_날_TryClaim하면_false를_돌려준다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 같은 날 수령한다.
        bool result = attendance.TryClaim(new DateTime(2026, 12, 8));

        // 확인: false여야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void _2026_12_08에_6칸을_받은_출석에_2026_12_09로_TryClaim하면_ClaimedCount는_7이_된다()
    {
        // 준비: 2026-12-08에 6칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(6, new DateTime(2026, 12, 8));

        // 실행: 2026-12-09로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 9));

        // 확인: 받은 칸 수가 7이어야 한다(한 바퀴 끝 바로 앞).
        Assert.That(attendance.ClaimedCount, Is.EqualTo(7));
    }

    [Test]
    public void _2026_12_08에_7칸을_받은_출석에_2026_12_20으로_TryClaim하면_ClaimedCount는_1이_된다()
    {
        // 준비: 2026-12-08에 7칸을 받은 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 12일 빠진 2026-12-20으로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 20));

        // 확인: 새 바퀴의 1칸이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void _마지막_날짜가_2026_12_09인_1칸_출석에서_2026_12_08로_물으면_BlockedFutureDate다()
    {
        // 준비: 마지막 날짜가 하루 뒤인 2026-12-09인 1칸 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 9));

        // 실행: 2026-12-08로 판정을 묻는다.
        AttendanceStatus status = attendance.GetStatus(new DateTime(2026, 12, 8));

        // 확인: 미래 날짜로 막힌 상태여야 한다.
        Assert.That(status, Is.EqualTo(AttendanceStatus.BlockedFutureDate));
    }

    [Test]
    public void _마지막_날짜가_2026_12_10인_1칸_출석에서_2026_12_08로_물으면_체크_칸_수는_1이다()
    {
        // 준비: 마지막 날짜가 2026-12-10인 1칸 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 10));

        // 실행: 2026-12-08로 체크 칸 수를 묻는다.
        int checkedCount = attendance.GetCheckedCount(new DateTime(2026, 12, 8));

        // 확인: ClaimedToday와 같은 모습인 1이어야 한다.
        Assert.That(checkedCount, Is.EqualTo(1));
    }

    [Test]
    public void _마지막_날짜가_2026_12_10인_7칸_출석에서_2026_12_08로_물으면_체크_칸_수는_7이다()
    {
        // 준비: 마지막 날짜가 2026-12-10인 7칸 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 10));

        // 실행: 2026-12-08로 체크 칸 수를 묻는다.
        int checkedCount = attendance.GetCheckedCount(new DateTime(2026, 12, 8));

        // 확인: 미래 날짜는 체크를 지우지 않으므로 7이어야 한다.
        Assert.That(checkedCount, Is.EqualTo(7));
    }

    [Test]
    public void _2026_12_10에_1칸을_받은_기록이_있는_출석에서_2026_12_08로_물으면_BlockedFutureDate다()
    {
        // 준비: 2026-12-10에 1칸을 받은 기록이 있는 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 10));

        // 실행: 2026-12-08로 판정을 묻는다.
        AttendanceStatus status = attendance.GetStatus(new DateTime(2026, 12, 8));

        // 확인: 미래 날짜로 막힌 상태여야 한다.
        Assert.That(status, Is.EqualTo(AttendanceStatus.BlockedFutureDate));
    }

    [Test]
    public void _2026_12_10에_1칸을_받은_기록이_있는_출석에_2026_12_08로_TryClaim하면_false를_돌려준다()
    {
        // 준비: 2026-12-10에 1칸을 받은 기록이 있는 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 10));

        // 실행: 2026-12-08로 수령한다.
        bool result = attendance.TryClaim(new DateTime(2026, 12, 8));

        // 확인: false여야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void _2026_12_10에_1칸을_받은_기록이_있는_출석에_2026_12_08로_TryClaim한_뒤_ClaimedCount는_1_그대로다()
    {
        // 준비: 2026-12-10에 1칸을 받은 기록이 있는 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 10));

        // 실행: 2026-12-08로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 8));

        // 확인: 받은 칸 수가 그대로 1이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void _2026_12_10에_1칸을_받은_기록이_있는_출석에_2026_12_08로_TryClaim한_뒤_LastClaimDate는_2026_12_10_그대로다()
    {
        // 준비: 2026-12-10에 1칸을 받은 기록이 있는 출석을 만든다.
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 10));

        // 실행: 2026-12-08로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 8));

        // 확인: 마지막 수령 날짜가 그대로 2026-12-10이어야 한다.
        Assert.That(attendance.LastClaimDate, Is.EqualTo(new DateTime(2026, 12, 10)));
    }

    [Test]
    public void _2026_12_10에_7칸을_받은_기록이_있는_출석에_2026_12_08로_TryClaim한_뒤_ClaimedCount는_7_그대로다()
    {
        // 준비: 2026-12-10에 7칸을 받은 기록이 있는 출석을 만든다.
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 10));

        // 실행: 2026-12-08로 수령한다.
        attendance.TryClaim(new DateTime(2026, 12, 8));

        // 확인: 받은 칸 수가 1로 돌아가지 않고 7 그대로여야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(7));
    }
}
