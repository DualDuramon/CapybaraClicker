using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 피버 설정의 값과 유효성 규칙을 검사한다.
public class FeverConfigTests
{
    private FeverConfig _config;
    private FeverConfig CreateConfig(int hits = 30, double duration = 10, double multiplier = 2)
    {
        _config = ScriptableObject.CreateInstance<FeverConfig>();
        typeof(FeverConfig).GetField("_requiredHits", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_config, hits);
        typeof(FeverConfig).GetField("_durationSeconds", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_config, duration);
        typeof(FeverConfig).GetField("_damageMultiplier", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_config, multiplier);
        return _config;
    }
    [TearDown]
    public void TearDown() { if (_config != null) Object.DestroyImmediate(_config); }

    [Test]
    public void 발동_횟수_필드에_30을_넣으면_30을_읽는다__1()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig();
        // 실행: 대상 동작을 수행한다.
        var value = config.RequiredHits;
        // 확인: 예상 결과를 확인한다.
        Assert.That(value, Is.EqualTo(30));
    }

    [Test]
    public void 지속_시간_필드에_10초를_넣으면_10초를_읽는다__2()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig();
        // 실행: 대상 동작을 수행한다.
        var value = config.DurationSeconds;
        // 확인: 예상 결과를 확인한다.
        Assert.That(value, Is.EqualTo(10));
    }

    [Test]
    public void 대미지_배율_필드에_2를_넣으면_2를_읽는다__3()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig();
        // 실행: 대상 동작을 수행한다.
        var value = config.DamageMultiplier;
        // 확인: 예상 결과를 확인한다.
        Assert.That(value, Is.EqualTo(2));
    }

    [Test]
    public void 발동_30회_지속_10초_배율_2를_설정하면_true다__4()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig();
        // 실행: 대상 동작을 수행한다.
        bool valid = config.IsValid;
        // 확인: 예상 결과를 확인한다.
        Assert.That(valid, Is.True);
    }

    [Test]
    public void 발동_1회_지속_0_5초_배율_1_5는_설정_범위에_포함된다__5()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig(1, 0.5, 1.5);
        // 실행: 대상 동작을 수행한다.
        bool valid = config.IsValid;
        // 확인: 예상 결과를 확인한다.
        Assert.That(valid, Is.True);
    }

    [Test]
    public void 발동_0회_지속_10초_배율_2이면_false다__6()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig(0);
        // 실행: 대상 동작을 수행한다.
        bool valid = config.IsValid;
        // 확인: 예상 결과를 확인한다.
        Assert.That(valid, Is.False);
    }

    [Test]
    public void 발동_마이너스1회_지속_10초_배율_2이면_false다__7()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig(-1);
        // 실행: 대상 동작을 수행한다.
        bool valid = config.IsValid;
        // 확인: 예상 결과를 확인한다.
        Assert.That(valid, Is.False);
    }

    [Test]
    public void 발동_30회_지속_0초_배율_2이면_false다__8()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig(30, 0);
        // 실행: 대상 동작을 수행한다.
        bool valid = config.IsValid;
        // 확인: 예상 결과를 확인한다.
        Assert.That(valid, Is.False);
    }

    [Test]
    public void 발동_30회_지속_마이너스1초_배율_2이면_false다__9()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig(30, -1);
        // 실행: 대상 동작을 수행한다.
        bool valid = config.IsValid;
        // 확인: 예상 결과를 확인한다.
        Assert.That(valid, Is.False);
    }

    [Test]
    public void 발동_30회_지속_10초_배율_1이면_false다__10()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig(30, 10, 1);
        // 실행: 대상 동작을 수행한다.
        bool valid = config.IsValid;
        // 확인: 예상 결과를 확인한다.
        Assert.That(valid, Is.False);
    }

    [Test]
    public void 발동_30회_지속_10초_배율_0_5이면_false다__11()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig(30, 10, 0.5);
        // 실행: 대상 동작을 수행한다.
        bool valid = config.IsValid;
        // 확인: 예상 결과를 확인한다.
        Assert.That(valid, Is.False);
    }

    [Test]
    public void 다른_값이_정상일_때_지속_시간이_double_NaN_double_PositiveInfinity_double_NegativeInfinity인_각_경우에_false다__12()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig();
        double[] values = { double.NaN, double.PositiveInfinity, double.NegativeInfinity };
        // 실행: 대상 동작을 수행한다.
        foreach (double value in values)
        {
            typeof(FeverConfig).GetField("_durationSeconds", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(config, value);
            Assert.That(config.IsValid, Is.False);
        }
        // 확인: 예상 결과를 확인한다.
        Assert.Pass();
    }

    [Test]
    public void 다른_값이_정상일_때_배율이_double_NaN_double_PositiveInfinity_double_NegativeInfinity인_각_경우에_false다__13()
    {
        // 준비: 입력 상태를 만든다.
        FeverConfig config = CreateConfig();
        double[] values = { double.NaN, double.PositiveInfinity, double.NegativeInfinity };
        // 실행: 대상 동작을 수행한다.
        foreach (double value in values)
        {
            typeof(FeverConfig).GetField("_damageMultiplier", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(config, value);
            Assert.That(config.IsValid, Is.False);
        }
        // 확인: 예상 결과를 확인한다.
        Assert.Pass();
    }

}
