using System;
using System.Collections;
using System.Reflection;
using System.Runtime.Serialization;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools;

// 피버 충전 상태의 규칙을 검사한다.
public class FeverStateTests
{
    private static FeverState CreateState(int charged = 0)
    {
        FeverState state = (FeverState)FormatterServices.GetUninitializedObject(typeof(FeverState));
        typeof(FeverState).GetField("_requiredHits", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(state, 30);
        typeof(FeverState).GetField("_chargedHits", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(state, charged);
        return state;
    }

    [Test]
    public void 발동_횟수_30으로_생성하면_충전량_0회에서_시작한다__1()
    {
        // 준비: 입력 상태를 만든다.

        // 실행: 대상 동작을 수행한다.
        FeverState state = new FeverState(30);
        // 확인: 예상 결과를 확인한다.
        Assert.That(state.ChargedHits, Is.EqualTo(0));
    }

    [Test]
    public void 발동_횟수_1로_생성하면_충전량_0회에서_시작한다__2()
    {
        // 준비: 입력 상태를 만든다.

        // 실행: 대상 동작을 수행한다.
        FeverState state = new FeverState(1);
        // 확인: 예상 결과를 확인한다.
        Assert.That(state.ChargedHits, Is.EqualTo(0));
    }

    [Test]
    public void 발동_횟수_0_또는_1로_생성하면_각_경우에_ArgumentOutOfRangeException을_던진다__3()
    {
        // 준비: 입력 상태를 만든다.
        int[] values = { 0, -1 };
        // 실행: 대상 동작을 수행한다.
        foreach (int value in values) Assert.Throws<ArgumentOutOfRangeException>(() => new FeverState(value));
        // 확인: 예상 결과를 확인한다.
        Assert.Pass();
    }

    [Test]
    public void 충전량_0회에서_ClickType_Manual을_처리하면_true를_반환한다__4()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState();
        // 실행: 대상 동작을 수행한다.
        bool result = state.TryCharge(ClickType.Manual);
        // 확인: 예상 결과를 확인한다.
        Assert.That(result, Is.True);
    }

    [Test]
    public void 충전량_0회에서_직접_타격_1회를_처리한_뒤_IReadOnlyFeverState로_읽으면_1회다__5()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState();
        // 실행: 대상 동작을 수행한다.
        state.TryCharge(ClickType.Manual);
        IReadOnlyFeverState view = state;
        // 확인: 예상 결과를 확인한다.
        Assert.That(view.ChargedHits, Is.EqualTo(1));
    }

    [Test]
    public void 발동_횟수_30회에서_첫_직접_타격을_처리한_뒤_IReadOnlyFeverState로_읽으면_1_30이다__6()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState();
        // 실행: 대상 동작을 수행한다.
        state.TryCharge(ClickType.Manual);
        IReadOnlyFeverState view = state;
        // 확인: 예상 결과를 확인한다.
        Assert.That(view.ChargeRatio, Is.EqualTo(1.0 / 30).Within(1e-9));
    }

    [UnityTest]
    public IEnumerator 직접_타격_1회_뒤_시간이_지나도_충전량이_유지된다__7()
    {
        // 직접 타격으로 충전하고 경과 전 상태를 확인한다.
        FeverState state = new FeverState(30);
        Assert.That(state.TryCharge(ClickType.Manual), Is.True);
        Assert.That(state.ChargedHits, Is.EqualTo(1));
        double start = EditorApplication.timeSinceStartup;

        // 실제 에디터 시간이 흐르는 동안 타격하지 않는다.
        while (EditorApplication.timeSinceStartup - start < 0.1)
        {
            yield return null;
        }

        // 경과 후에도 충전량과 비율이 유지된다.
        Assert.That(state.ChargedHits, Is.EqualTo(1));
        Assert.That(state.ChargeRatio, Is.EqualTo(1.0 / 30).Within(1e-9));
    }

    [Test]
    public void 발동_횟수_30회이고_타격_전이면_비율은_0이다__8()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState();
        // 실행: 대상 동작을 수행한다.
        double value = state.ChargeRatio;
        // 확인: 예상 결과를 확인한다.
        Assert.That(value, Is.EqualTo(0));
    }

    [Test]
    public void 발동_횟수_30회이고_28회_충전된_상태에서_직접_타격하면_true를_반환한다__9()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState(28);
        // 실행: 대상 동작을 수행한다.
        bool value = state.TryCharge(ClickType.Manual);
        // 확인: 예상 결과를 확인한다.
        Assert.That(value, Is.True);
    }

    [Test]
    public void 발동_횟수_30회이고_28회_충전된_상태에서_직접_타격하면_29회가_된다__10()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState(28);
        // 실행: 대상 동작을 수행한다.
        state.TryCharge(ClickType.Manual);
        // 확인: 예상 결과를 확인한다.
        Assert.That(state.ChargedHits, Is.EqualTo(29));
    }

    [Test]
    public void 발동_횟수_30회이고_28회_충전된_상태에서_직접_타격하면_29_30이_된다__11()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState(28);
        // 실행: 대상 동작을 수행한다.
        state.TryCharge(ClickType.Manual);
        // 확인: 예상 결과를 확인한다.
        Assert.That(state.ChargeRatio, Is.EqualTo(29.0 / 30).Within(1e-9));
    }

    [Test]
    public void 직접_타격_1회로_충전한_뒤_ClickType_Auto를_넘기면_false를_반환한다__12()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState(1);
        // 실행: 대상 동작을 수행한다.
        bool value = state.TryCharge(ClickType.Auto);
        // 확인: 예상 결과를 확인한다.
        Assert.That(value, Is.False);
    }

    [Test]
    public void 직접_타격_1회로_충전한_뒤_ClickType_Auto를_넘기면_충전_횟수는_1회다__13()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState(1);
        // 실행: 대상 동작을 수행한다.
        state.TryCharge(ClickType.Auto);
        // 확인: 예상 결과를 확인한다.
        Assert.That(state.ChargedHits, Is.EqualTo(1));
    }

    [Test]
    public void 직접_타격_1회로_충전한_뒤_ClickType_99를_넘기면_false를_반환한다__14()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState(1);
        // 실행: 대상 동작을 수행한다.
        bool value = state.TryCharge((ClickType)99);
        // 확인: 예상 결과를 확인한다.
        Assert.That(value, Is.False);
    }

    [Test]
    public void 직접_타격_1회로_충전한_뒤_ClickType_99를_넘기면_충전_횟수는_1회다__15()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState(1);
        // 실행: 대상 동작을 수행한다.
        state.TryCharge((ClickType)99);
        // 확인: 예상 결과를 확인한다.
        Assert.That(state.ChargedHits, Is.EqualTo(1));
    }

    [Test]
    public void 발동_횟수_30회이고_29회_충전된_상태에서_직접_타격하면_이슈_1에서는_false를_반환한다__16()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState(29);
        // 실행: 대상 동작을 수행한다.
        bool value = state.TryCharge(ClickType.Manual);
        // 확인: 예상 결과를 확인한다.
        Assert.That(value, Is.False);
    }

    [Test]
    public void 발동_횟수_30회이고_29회_충전된_상태에서_직접_타격하면_이슈_1에서는_충전_횟수가_29회로_유지된다__17()
    {
        // 준비: 입력 상태를 만든다.
        FeverState state = CreateState(29);
        // 실행: 대상 동작을 수행한다.
        state.TryCharge(ClickType.Manual);
        // 확인: 예상 결과를 확인한다.
        Assert.That(state.ChargedHits, Is.EqualTo(29));
    }

}
