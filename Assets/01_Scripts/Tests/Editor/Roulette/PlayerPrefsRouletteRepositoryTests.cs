using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 룰렛 저장소가 쓴 횟수와 마지막 날짜를 계정별로 저장하고, 깨진 값은 경고와 함께 0회로 불러오는지 확인하는 테스트.
public class PlayerPrefsRouletteRepositoryTests
{
    private const string EmailA = "roulette-test-a@test.com";
    private const string EmailB = "roulette-test-b@test.com";

    private static readonly DateTime Day = new DateTime(2026, 12, 9);

    // 테스트 전용 이메일의 키를 지운다.
    [SetUp]
    public void SetUp()
    {
        DeleteKeys(EmailA);
        DeleteKeys(EmailB);
    }

    // 테스트 전용 이메일의 키를 지운다.
    [TearDown]
    public void TearDown()
    {
        DeleteKeys(EmailA);
        DeleteKeys(EmailB);
    }

    private static string CountKey(string email)
    {
        return $"{email}_Roulette_UsedCount";
    }

    private static string DateKey(string email)
    {
        return $"{email}_Roulette_LastSpinDate";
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

    // 깨진 값을 불러오면 경고 하나를 남기고 0회, 날짜 없음이어야 한다.
    private static void AssertLoadsAsEmptyWithWarning()
    {
        // 준비: 경고 하나를 기대한다.
        LogAssert.Expect(LogType.Warning, new Regex("깨져"));

        // 실행: 불러온다.
        RouletteSpins loaded = new PlayerPrefsRouletteRepository(EmailA).Load();

        // 확인: 0회, 날짜 없음이고 다른 로그는 없어야 한다.
        Assert.That(loaded.UsedCount, Is.EqualTo(0));
        Assert.That(loaded.LastSpinDate, Is.Null);
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 키가_없는_이메일이면_0회_날짜_없음이고_경고가_없다()
    {
        // 준비: 키가 없는 상태의 저장소를 만든다.
        PlayerPrefsRouletteRepository repository = new PlayerPrefsRouletteRepository(EmailA);

        // 실행: 불러온다.
        RouletteSpins loaded = repository.Load();

        // 확인: 0회, 날짜 없음이고 경고가 없어야 한다.
        Assert.That(loaded.UsedCount, Is.EqualTo(0));
        Assert.That(loaded.LastSpinDate, Is.Null);
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 저장한_2회_2026_12_09를_같은_이메일로_불러오면_같은_값이다()
    {
        // 준비: 2회, 2026-12-09를 저장한다.
        new PlayerPrefsRouletteRepository(EmailA).Save(new RouletteSpins(2, Day));

        // 실행: 같은 이메일로 새 저장소를 만들어 불러온다.
        RouletteSpins loaded = new PlayerPrefsRouletteRepository(EmailA).Load();

        // 확인: 횟수와 날짜가 같아야 한다.
        Assert.That(loaded.UsedCount, Is.EqualTo(2));
        Assert.That(loaded.LastSpinDate, Is.EqualTo(Day));
    }

    [Test]
    public void 저장하면_키에_횟수와_yyyy_MM_dd_날짜가_들어간다()
    {
        // 준비·실행: 3회, 2026-12-09를 저장한다.
        new PlayerPrefsRouletteRepository(EmailA).Save(new RouletteSpins(3, Day));

        // 확인: 키 값이 3과 "2026-12-09"여야 한다.
        Assert.That(PlayerPrefs.GetInt(CountKey(EmailA), -1), Is.EqualTo(3));
        Assert.That(PlayerPrefs.GetString(DateKey(EmailA), string.Empty), Is.EqualTo("2026-12-09"));
    }

    [Test]
    public void 이메일_A로_저장하고_이메일_B로_불러오면_0회_날짜_없음이다()
    {
        // 준비: A로 3회를 저장한다.
        new PlayerPrefsRouletteRepository(EmailA).Save(new RouletteSpins(3, Day));

        // 실행: B로 불러온다.
        RouletteSpins loaded = new PlayerPrefsRouletteRepository(EmailB).Load();

        // 확인: B는 0회, 날짜 없음이어야 한다.
        Assert.That(loaded.UsedCount, Is.EqualTo(0));
        Assert.That(loaded.LastSpinDate, Is.Null);
    }

    [Test]
    public void _0회_날짜_없음을_저장하면_날짜_키를_지운다()
    {
        // 준비: 3회가 이미 저장돼 있다.
        WriteRaw(EmailA, 3, "2026-12-09");

        // 실행: 0회, 날짜 없음을 저장하고 불러온다.
        PlayerPrefsRouletteRepository repository = new PlayerPrefsRouletteRepository(EmailA);
        repository.Save(new RouletteSpins(0, null));
        RouletteSpins loaded = repository.Load();

        // 확인: 날짜 키가 없고 경고 없이 0회여야 한다.
        Assert.That(PlayerPrefs.HasKey(DateKey(EmailA)), Is.False);
        Assert.That(loaded.UsedCount, Is.EqualTo(0));
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 저장된_횟수가_4이면_경고를_남기고_0회_날짜_없음이다()
    {
        // 준비: 범위 밖 횟수.
        WriteRaw(EmailA, 4, "2026-12-09");

        // 실행·확인
        AssertLoadsAsEmptyWithWarning();
    }

    [Test]
    public void 저장된_횟수가_마이너스1이면_경고를_남기고_0회_날짜_없음이다()
    {
        // 준비: 범위 밖 횟수.
        WriteRaw(EmailA, -1, "2026-12-09");

        // 실행·확인
        AssertLoadsAsEmptyWithWarning();
    }

    [Test]
    public void 저장된_날짜가_abc이면_경고를_남기고_0회_날짜_없음이다()
    {
        // 준비: 읽을 수 없는 날짜.
        WriteRaw(EmailA, 2, "abc");

        // 실행·확인
        AssertLoadsAsEmptyWithWarning();
    }

    [Test]
    public void 횟수가_2인데_날짜_키가_없으면_경고를_남기고_0회_날짜_없음이다()
    {
        // 준비: 날짜 없이 횟수만 있다.
        WriteRaw(EmailA, 2, null);

        // 실행·확인
        AssertLoadsAsEmptyWithWarning();
    }

    [Test]
    public void 횟수가_0인데_날짜가_있으면_경고를_남기고_0회_날짜_없음이다()
    {
        // 준비: 0회인데 날짜가 있다.
        WriteRaw(EmailA, 0, "2026-12-09");

        // 실행·확인
        AssertLoadsAsEmptyWithWarning();
    }

    [Test]
    public void 이메일이_비어_있으면_ArgumentException을_던진다()
    {
        // 실행·확인: 빈 문자열, 공백, null 모두 예외여야 한다.
        Assert.Throws<ArgumentException>(() => new PlayerPrefsRouletteRepository(string.Empty));
        Assert.Throws<ArgumentException>(() => new PlayerPrefsRouletteRepository("   "));
        Assert.Throws<ArgumentException>(() => new PlayerPrefsRouletteRepository(null));
    }
}
