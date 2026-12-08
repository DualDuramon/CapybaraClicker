using System;
using System.Globalization;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 출석 저장소가 받은 칸 수와 마지막 수령 날짜를 계정별로 저장하고, 깨진 값은 경고와 함께 0칸으로 불러오는지 확인하는 테스트.
public class PlayerPrefsAttendanceRepositoryTests
{
    private const string EmailA = "attendance-test-a@test.com";
    private const string EmailB = "attendance-test-b@test.com";

    private CultureInfo _originalCulture;

    // 테스트 전용 이메일의 키를 지우고 현재 문화권을 적어 둔다.
    [SetUp]
    public void SetUp()
    {
        _originalCulture = CultureInfo.CurrentCulture;
        DeleteKeys(EmailA);
        DeleteKeys(EmailB);
    }

    // 문화권을 되돌리고 테스트 전용 이메일의 키를 지운다.
    [TearDown]
    public void TearDown()
    {
        CultureInfo.CurrentCulture = _originalCulture;
        DeleteKeys(EmailA);
        DeleteKeys(EmailB);
    }

    private static string CountKey(string email)
    {
        return $"{email}_Attendance_ClaimedCount";
    }

    private static string DateKey(string email)
    {
        return $"{email}_Attendance_LastClaimDate";
    }

    private static void DeleteKeys(string email)
    {
        PlayerPrefs.DeleteKey(CountKey(email));
        PlayerPrefs.DeleteKey(DateKey(email));
    }

    // 저장소를 거치지 않고 PlayerPrefs에 직접 값을 쓴다. 날짜가 null이면 날짜 키는 쓰지 않는다.
    private static void WriteRaw(string email, int count, string date)
    {
        PlayerPrefs.SetInt(CountKey(email), count);
        if (date != null)
        {
            PlayerPrefs.SetString(DateKey(email), date);
        }
    }

    // ---------- 정상 ----------

    [Test]
    public void 이메일_attendance_test_a로_만들면_예외_없이_만들어진다()
    {
        // 준비: 없음.

        // 실행: 테스트 이메일로 저장소를 만든다.
        TestDelegate create = () => new PlayerPrefsAttendanceRepository(EmailA);

        // 확인: 예외가 없어야 한다.
        Assert.DoesNotThrow(create);
    }

    [Test]
    public void 저장된_키가_없으면_ClaimedCount는_0이다()
    {
        // 준비: 키가 없는 상태의 저장소를 만든다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);

        // 실행: 불러온다.
        Attendance loaded = repository.Load();

        // 확인: 받은 칸 수가 0이어야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(0));
    }

    [Test]
    public void 저장된_키가_없으면_LastClaimDate는_null이다()
    {
        // 준비: 키가 없는 상태의 저장소를 만든다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);

        // 실행: 불러온다.
        Attendance loaded = repository.Load();

        // 확인: 마지막 수령 날짜가 없어야 한다.
        Assert.That(loaded.LastClaimDate, Is.Null);
    }

    [Test]
    public void 저장한_3칸_2026_12_08을_Load하면_ClaimedCount는_3이다()
    {
        // 준비: 저장소와 3칸, 2026-12-08인 출석을 만든다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        Attendance attendance = new Attendance(3, new DateTime(2026, 12, 8));

        // 실행: 저장한 뒤 같은 이메일로 불러온다.
        repository.Save(attendance);
        Attendance loaded = new PlayerPrefsAttendanceRepository(EmailA).Load();

        // 확인: 받은 칸 수가 3이어야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(3));
    }

    [Test]
    public void 저장한_3칸_2026_12_08을_Load하면_LastClaimDate는_2026_12_08이다()
    {
        // 준비: 저장소와 3칸, 2026-12-08인 출석을 만든다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        Attendance attendance = new Attendance(3, new DateTime(2026, 12, 8));

        // 실행: 저장한 뒤 같은 이메일로 불러온다.
        repository.Save(attendance);
        Attendance loaded = new PlayerPrefsAttendanceRepository(EmailA).Load();

        // 확인: 마지막 수령 날짜가 2026-12-08이어야 한다.
        Assert.That(loaded.LastClaimDate, Is.EqualTo(new DateTime(2026, 12, 8)));
    }

    [Test]
    public void 저장하면_PlayerPrefs의_ClaimedCount_값이_3이다()
    {
        // 준비: 저장소와 3칸, 2026-12-08인 출석을 만든다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        Attendance attendance = new Attendance(3, new DateTime(2026, 12, 8));

        // 실행: 저장한다.
        repository.Save(attendance);

        // 확인: 칸 수 키의 값이 3이어야 한다.
        Assert.That(PlayerPrefs.GetInt(CountKey(EmailA), -1), Is.EqualTo(3));
    }

    [Test]
    public void 저장하면_PlayerPrefs의_LastClaimDate_값이_문자열_2026_12_08이다()
    {
        // 준비: 저장소와 3칸, 2026-12-08인 출석을 만든다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        Attendance attendance = new Attendance(3, new DateTime(2026, 12, 8));

        // 실행: 저장한다.
        repository.Save(attendance);

        // 확인: 날짜 키의 값이 문자열 2026-12-08이어야 한다.
        Assert.That(PlayerPrefs.GetString(DateKey(EmailA), string.Empty), Is.EqualTo("2026-12-08"));
    }

    [Test]
    public void 먼저_3칸을_저장했어도_4칸_2026_12_09를_저장하고_Load하면_ClaimedCount는_4다()
    {
        // 준비: 3칸, 2026-12-08이 이미 저장된 상태를 PlayerPrefs로 만든다.
        WriteRaw(EmailA, 3, "2026-12-08");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);

        // 실행: 4칸, 2026-12-09를 저장하고 불러온다.
        repository.Save(new Attendance(4, new DateTime(2026, 12, 9)));
        Attendance loaded = repository.Load();

        // 확인: 받은 칸 수가 4여야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(4));
    }

    [Test]
    public void 먼저_3칸을_저장했어도_4칸_2026_12_09를_저장하고_Load하면_LastClaimDate는_2026_12_09다()
    {
        // 준비: 3칸, 2026-12-08이 이미 저장된 상태를 PlayerPrefs로 만든다.
        WriteRaw(EmailA, 3, "2026-12-08");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);

        // 실행: 4칸, 2026-12-09를 저장하고 불러온다.
        repository.Save(new Attendance(4, new DateTime(2026, 12, 9)));
        Attendance loaded = repository.Load();

        // 확인: 마지막 수령 날짜가 2026-12-09여야 한다.
        Assert.That(loaded.LastClaimDate, Is.EqualTo(new DateTime(2026, 12, 9)));
    }

    [Test]
    public void 이메일_A로_저장하고_이메일_B로_Load하면_ClaimedCount는_0이다()
    {
        // 준비: 이메일 A, B의 저장소를 만든다.
        PlayerPrefsAttendanceRepository repositoryA = new PlayerPrefsAttendanceRepository(EmailA);
        PlayerPrefsAttendanceRepository repositoryB = new PlayerPrefsAttendanceRepository(EmailB);

        // 실행: A로 3칸, 2026-12-08을 저장하고 B로 불러온다.
        repositoryA.Save(new Attendance(3, new DateTime(2026, 12, 8)));
        Attendance loaded = repositoryB.Load();

        // 확인: B의 받은 칸 수는 0이어야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(0));
    }

    [Test]
    public void 이메일_A로_저장하고_이메일_B로_Load하면_LastClaimDate는_null이다()
    {
        // 준비: 이메일 A, B의 저장소를 만든다.
        PlayerPrefsAttendanceRepository repositoryA = new PlayerPrefsAttendanceRepository(EmailA);
        PlayerPrefsAttendanceRepository repositoryB = new PlayerPrefsAttendanceRepository(EmailB);

        // 실행: A로 3칸, 2026-12-08을 저장하고 B로 불러온다.
        repositoryA.Save(new Attendance(3, new DateTime(2026, 12, 8)));
        Attendance loaded = repositoryB.Load();

        // 확인: B의 마지막 수령 날짜는 없어야 한다.
        Assert.That(loaded.LastClaimDate, Is.Null);
    }

    // ---------- 경계 ----------

    [Test]
    public void 먼저_3칸을_저장했어도_0칸_날짜_없음을_저장하고_Load하면_ClaimedCount는_0이다()
    {
        // 준비: 3칸, 2026-12-08이 이미 저장된 상태를 PlayerPrefs로 만든다.
        WriteRaw(EmailA, 3, "2026-12-08");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);

        // 실행: 0칸, 날짜 없음을 저장하고 불러온다.
        repository.Save(new Attendance(0, null));
        Attendance loaded = repository.Load();

        // 확인: 받은 칸 수가 0이어야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(0));
    }

    [Test]
    public void 먼저_3칸을_저장했어도_0칸_날짜_없음을_저장하고_Load하면_LastClaimDate는_null이고_경고_로그는_없다()
    {
        // 준비: 3칸, 2026-12-08이 이미 저장된 상태를 PlayerPrefs로 만든다.
        WriteRaw(EmailA, 3, "2026-12-08");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);

        // 실행: 0칸, 날짜 없음을 저장하고 불러온다.
        repository.Save(new Attendance(0, null));
        Attendance loaded = repository.Load();

        // 확인: 날짜가 null이고 예상하지 못한 로그(경고 포함)가 없어야 한다.
        Assert.That(loaded.LastClaimDate, Is.Null);
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 저장한_1칸을_Load하면_ClaimedCount는_1이다()
    {
        // 준비: 저장소와 1칸, 2026-12-08인 출석을 만든다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        Attendance attendance = new Attendance(1, new DateTime(2026, 12, 8));

        // 실행: 저장한 뒤 불러온다.
        repository.Save(attendance);
        Attendance loaded = repository.Load();

        // 확인: 받은 칸 수가 1이어야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void 저장한_7칸을_Load하면_ClaimedCount는_7이다()
    {
        // 준비: 저장소와 7칸, 2026-12-08인 출석을 만든다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 저장한 뒤 불러온다.
        repository.Save(attendance);
        Attendance loaded = repository.Load();

        // 확인: 받은 칸 수가 7이어야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(7));
    }

    [Test]
    public void 저장한_7칸을_Load하면_LastClaimDate는_2026_12_08이다()
    {
        // 준비: 저장소와 7칸, 2026-12-08인 출석을 만든다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        Attendance attendance = new Attendance(7, new DateTime(2026, 12, 8));

        // 실행: 저장한 뒤 불러온다.
        repository.Save(attendance);
        Attendance loaded = repository.Load();

        // 확인: 마지막 수령 날짜가 2026-12-08이어야 한다.
        Assert.That(loaded.LastClaimDate, Is.EqualTo(new DateTime(2026, 12, 8)));
    }

    [Test]
    public void 문화권이_th_TH일_때_2026_12_08을_저장하면_날짜_키_값은_문자열_2026_12_08이다()
    {
        // 준비: 불기 연도를 쓰는 th-TH 문화권으로 바꾸고 저장소와 출석을 만든다.
        CultureInfo.CurrentCulture = new CultureInfo("th-TH");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        Attendance attendance = new Attendance(3, new DateTime(2026, 12, 8));

        // 실행: 저장한다.
        repository.Save(attendance);

        // 확인: 날짜 키의 값이 서기 연도 문자열 2026-12-08이어야 한다.
        Assert.That(PlayerPrefs.GetString(DateKey(EmailA), string.Empty), Is.EqualTo("2026-12-08"));
    }

    [Test]
    public void 문화권이_th_TH일_때_날짜_키가_2026_12_08이면_LastClaimDate는_2026_12_08이다()
    {
        // 준비: 3칸, 2026-12-08이 저장된 상태를 PlayerPrefs로 만들고 문화권을 th-TH로 바꾼다.
        WriteRaw(EmailA, 3, "2026-12-08");
        CultureInfo.CurrentCulture = new CultureInfo("th-TH");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);

        // 실행: 불러온다.
        Attendance loaded = repository.Load();

        // 확인: 마지막 수령 날짜가 2026-12-08이어야 한다.
        Assert.That(loaded.LastClaimDate, Is.EqualTo(new DateTime(2026, 12, 8)));
    }

    // ---------- 예외 ----------

    [Test]
    public void 이메일이_빈_문자열이면_ArgumentException을_던진다()
    {
        // 준비: 없음.

        // 실행: 빈 문자열 이메일로 저장소를 만든다.
        TestDelegate create = () => new PlayerPrefsAttendanceRepository(string.Empty);

        // 확인: ArgumentException이어야 한다.
        Assert.Throws<ArgumentException>(create);
    }

    [Test]
    public void 이메일이_공백뿐이면_ArgumentException을_던진다()
    {
        // 준비: 없음.

        // 실행: 공백뿐인 이메일로 저장소를 만든다.
        TestDelegate create = () => new PlayerPrefsAttendanceRepository("   ");

        // 확인: ArgumentException이어야 한다.
        Assert.Throws<ArgumentException>(create);
    }

    [Test]
    public void 이메일이_null이면_ArgumentException을_던진다()
    {
        // 준비: 없음.

        // 실행: null 이메일로 저장소를 만든다.
        TestDelegate create = () => new PlayerPrefsAttendanceRepository(null);

        // 확인: ArgumentException이어야 한다.
        Assert.Throws<ArgumentException>(create);
    }

    [Test]
    public void 저장된_칸_수가_9이면_경고_로그가_한_번_남는다()
    {
        // 준비: 칸 수 9, 날짜 2026-12-08이 저장된 상태를 만든다.
        WriteRaw(EmailA, 9, "2026-12-08");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        LogAssert.Expect(LogType.Warning, new Regex(".*"));

        // 실행: 불러온다.
        repository.Load();

        // 확인: 경고가 한 번만 남고 다른 로그는 없어야 한다.
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 저장된_칸_수가_9이면_0칸_날짜_없음으로_불러온다()
    {
        // 준비: 칸 수 9, 날짜 2026-12-08이 저장된 상태를 만든다.
        WriteRaw(EmailA, 9, "2026-12-08");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        LogAssert.Expect(LogType.Warning, new Regex(".*"));

        // 실행: 불러온다.
        Attendance loaded = repository.Load();

        // 확인: 0칸, 날짜 없음이어야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(0));
        Assert.That(loaded.LastClaimDate, Is.Null);
    }

    [Test]
    public void 저장된_칸_수가_마이너스1이면_경고_로그가_한_번_남는다()
    {
        // 준비: 칸 수 -1, 날짜 2026-12-08이 저장된 상태를 만든다.
        WriteRaw(EmailA, -1, "2026-12-08");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        LogAssert.Expect(LogType.Warning, new Regex(".*"));

        // 실행: 불러온다.
        repository.Load();

        // 확인: 경고가 한 번만 남고 다른 로그는 없어야 한다.
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 저장된_칸_수가_마이너스1이면_0칸_날짜_없음으로_불러온다()
    {
        // 준비: 칸 수 -1, 날짜 2026-12-08이 저장된 상태를 만든다.
        WriteRaw(EmailA, -1, "2026-12-08");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        LogAssert.Expect(LogType.Warning, new Regex(".*"));

        // 실행: 불러온다.
        Attendance loaded = repository.Load();

        // 확인: 0칸, 날짜 없음이어야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(0));
        Assert.That(loaded.LastClaimDate, Is.Null);
    }

    [Test]
    public void 저장된_칸_수가_2이고_날짜가_abc이면_경고_로그가_한_번_남는다()
    {
        // 준비: 칸 수 2, 날짜 abc가 저장된 상태를 만든다.
        WriteRaw(EmailA, 2, "abc");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        LogAssert.Expect(LogType.Warning, new Regex(".*"));

        // 실행: 불러온다.
        repository.Load();

        // 확인: 경고가 한 번만 남고 다른 로그는 없어야 한다.
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 저장된_칸_수가_2이고_날짜가_abc이면_0칸_날짜_없음으로_불러온다()
    {
        // 준비: 칸 수 2, 날짜 abc가 저장된 상태를 만든다.
        WriteRaw(EmailA, 2, "abc");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        LogAssert.Expect(LogType.Warning, new Regex(".*"));

        // 실행: 불러온다.
        Attendance loaded = repository.Load();

        // 확인: 0칸, 날짜 없음이어야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(0));
        Assert.That(loaded.LastClaimDate, Is.Null);
    }

    [Test]
    public void 저장된_칸_수가_2이고_날짜_키가_없으면_경고_로그가_한_번_남는다()
    {
        // 준비: 칸 수 2만 저장되고 날짜 키는 없는 상태를 만든다.
        WriteRaw(EmailA, 2, null);
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        LogAssert.Expect(LogType.Warning, new Regex(".*"));

        // 실행: 불러온다.
        repository.Load();

        // 확인: 경고가 한 번만 남고 다른 로그는 없어야 한다.
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 저장된_칸_수가_2이고_날짜_키가_없으면_0칸_날짜_없음으로_불러온다()
    {
        // 준비: 칸 수 2만 저장되고 날짜 키는 없는 상태를 만든다.
        WriteRaw(EmailA, 2, null);
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        LogAssert.Expect(LogType.Warning, new Regex(".*"));

        // 실행: 불러온다.
        Attendance loaded = repository.Load();

        // 확인: 0칸, 날짜 없음이어야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(0));
        Assert.That(loaded.LastClaimDate, Is.Null);
    }

    [Test]
    public void 저장된_칸_수가_0이고_날짜가_2026_12_08이면_경고_로그가_한_번_남는다()
    {
        // 준비: 칸 수 0, 날짜 2026-12-08이 저장된 상태를 만든다.
        WriteRaw(EmailA, 0, "2026-12-08");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        LogAssert.Expect(LogType.Warning, new Regex(".*"));

        // 실행: 불러온다.
        repository.Load();

        // 확인: 경고가 한 번만 남고 다른 로그는 없어야 한다.
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 저장된_칸_수가_0이고_날짜가_2026_12_08이면_0칸_날짜_없음으로_불러온다()
    {
        // 준비: 칸 수 0, 날짜 2026-12-08이 저장된 상태를 만든다.
        WriteRaw(EmailA, 0, "2026-12-08");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        LogAssert.Expect(LogType.Warning, new Regex(".*"));

        // 실행: 불러온다.
        Attendance loaded = repository.Load();

        // 확인: 0칸, 날짜 없음이어야 한다.
        Assert.That(loaded.ClaimedCount, Is.EqualTo(0));
        Assert.That(loaded.LastClaimDate, Is.Null);
    }
}
