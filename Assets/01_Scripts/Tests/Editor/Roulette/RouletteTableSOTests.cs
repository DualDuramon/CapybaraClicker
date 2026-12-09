using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 룰렛 테이블(RouletteTableSO)이 항상 6칸을 돌려주고, 데이터 오류에만 경고를 남기는지 확인하는 테스트.
public class RouletteTableSOTests
{
    // 테스트마다 만든 테이블. TearDown에서 지운다.
    private readonly List<RouletteTableSO> _createdTables = new List<RouletteTableSO>();

    [TearDown]
    public void TearDown()
    {
        // 만든 ScriptableObject를 모두 지운다.
        foreach (RouletteTableSO table in _createdTables)
        {
            Object.DestroyImmediate(table);
        }

        _createdTables.Clear();
    }

    // 기획 데이터 6칸: 1·2·3·5·10·30젬, 가중치 35·25·20·12·6·2.
    public static List<RouletteSlot> CreatePlanSlots()
    {
        return new List<RouletteSlot>
        {
            new RouletteSlot(CurrencyType.Gem, 1, 35),
            new RouletteSlot(CurrencyType.Gem, 2, 25),
            new RouletteSlot(CurrencyType.Gem, 3, 20),
            new RouletteSlot(CurrencyType.Gem, 5, 12),
            new RouletteSlot(CurrencyType.Gem, 10, 6),
            new RouletteSlot(CurrencyType.Gem, 30, 2),
        };
    }

    // 주어진 항목으로 테이블을 만든다. null 항목도 넣을 수 있도록 리플렉션으로 채운다.
    public RouletteTableSO CreateTable(List<RouletteSlot> slots)
    {
        RouletteTableSO table = ScriptableObject.CreateInstance<RouletteTableSO>();
        typeof(RouletteTableSO)
            .GetField("_slots", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(table, slots);
        _createdTables.Add(table);
        return table;
    }

    [Test]
    public void 기획_데이터면_6칸을_순서대로_돌려준다()
    {
        // 준비: 기획 데이터 테이블.
        RouletteTableSO table = CreateTable(CreatePlanSlots());

        // 실행: 칸을 읽는다.
        IReadOnlyList<RouletteSlot> slots = table.GetSlots();

        // 확인: 수량이 1, 2, 3, 5, 10, 30 순서여야 한다.
        Assert.That(slots.Count, Is.EqualTo(6));
        double[] amounts = new double[6];
        for (int i = 0; i < 6; i++)
        {
            amounts[i] = slots[i].Amount;
        }

        Assert.That(amounts, Is.EqualTo(new double[] { 1, 2, 3, 5, 10, 30 }));
    }

    [Test]
    public void 항목이_8개면_앞_6개만_순서대로_돌려준다()
    {
        // 준비: 기획 데이터 뒤에 100젬, 200젬 두 개를 더한다.
        List<RouletteSlot> source = CreatePlanSlots();
        source.Add(new RouletteSlot(CurrencyType.Gem, 100, 1));
        source.Add(new RouletteSlot(CurrencyType.Gem, 200, 1));
        RouletteTableSO table = CreateTable(source);

        // 실행: 칸을 읽는다.
        IReadOnlyList<RouletteSlot> slots = table.GetSlots();

        // 확인: 6칸이고 마지막 칸은 30젬이어야 한다.
        Assert.That(slots.Count, Is.EqualTo(6));
        Assert.That(slots[0].Amount, Is.EqualTo(1));
        Assert.That(slots[5].Amount, Is.EqualTo(30));
        Assert.That(slots[5].IsEmpty, Is.False);
    }

    [Test]
    public void 항목이_4개면_6칸을_돌려주고_4번_5번은_빈_칸이다()
    {
        // 준비: 앞 4개만 남긴다.
        RouletteTableSO table = CreateTable(CreatePlanSlots().GetRange(0, 4));

        // 실행: 칸을 읽는다.
        IReadOnlyList<RouletteSlot> slots = table.GetSlots();

        // 확인: 6칸이고 0~3번은 데이터, 4·5번은 가중치 0인 빈 칸이어야 한다.
        Assert.That(slots.Count, Is.EqualTo(6));
        Assert.That(slots[3].IsEmpty, Is.False);
        Assert.That(slots[3].Amount, Is.EqualTo(5));
        Assert.That(slots[4].IsEmpty, Is.True);
        Assert.That(slots[5].IsEmpty, Is.True);
        Assert.That(slots[4].Weight, Is.EqualTo(0));
        Assert.That(slots[5].Weight, Is.EqualTo(0));
    }

    [Test]
    public void 항목이_없으면_6칸_모두_빈_칸이다()
    {
        // 준비: 빈 목록.
        RouletteTableSO table = CreateTable(new List<RouletteSlot>());

        // 실행: 칸을 읽는다.
        IReadOnlyList<RouletteSlot> slots = table.GetSlots();

        // 확인: 6칸 모두 빈 칸이어야 한다.
        Assert.That(slots.Count, Is.EqualTo(6));
        foreach (RouletteSlot slot in slots)
        {
            Assert.That(slot.IsEmpty, Is.True);
        }
    }

    [Test]
    public void 목록이_null이면_6칸_모두_빈_칸이다()
    {
        // 준비: 목록 자체가 null.
        RouletteTableSO table = CreateTable(null);

        // 실행: 칸을 읽는다.
        IReadOnlyList<RouletteSlot> slots = table.GetSlots();

        // 확인: 6칸 모두 빈 칸이어야 한다.
        Assert.That(slots.Count, Is.EqualTo(6));
        Assert.That(slots[0].IsEmpty, Is.True);
    }

    [Test]
    public void 음수_가중치는_0으로_돌려준다()
    {
        // 준비: 2번 칸 가중치를 -10으로 바꾼다.
        List<RouletteSlot> source = CreatePlanSlots();
        source[2] = new RouletteSlot(CurrencyType.Gem, 3, -10);
        RouletteTableSO table = CreateTable(source);

        // 실행: 칸을 읽는다.
        IReadOnlyList<RouletteSlot> slots = table.GetSlots();

        // 확인: 2번 칸 가중치가 0이고 빈 칸은 아니어야 한다.
        Assert.That(slots[2].Weight, Is.EqualTo(0));
        Assert.That(slots[2].IsEmpty, Is.False);
    }

    [Test]
    public void 수량이_0이나_음수이고_가중치가_정상이면_경고가_없다()
    {
        // 준비: 3번 칸 수량 -5, 4번 칸 수량 0, 가중치는 그대로인 6칸.
        List<RouletteSlot> source = CreatePlanSlots();
        source[3] = new RouletteSlot(CurrencyType.Gem, -5, 12);
        source[4] = new RouletteSlot(CurrencyType.Gem, 0, 6);
        RouletteTableSO table = CreateTable(source);

        // 실행: 경고를 검사한다.
        table.LogWarnings();

        // 확인: 어떤 로그도 남지 않아야 한다.
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 기획_데이터면_경고가_없다()
    {
        // 준비: 기획 데이터 테이블.
        RouletteTableSO table = CreateTable(CreatePlanSlots());

        // 실행: 경고를 검사한다.
        table.LogWarnings();

        // 확인: 어떤 로그도 남지 않아야 한다.
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 항목이_8개면_경고가_한_번_남는다()
    {
        // 준비: 8개 항목.
        List<RouletteSlot> source = CreatePlanSlots();
        source.Add(new RouletteSlot(CurrencyType.Gem, 100, 1));
        source.Add(new RouletteSlot(CurrencyType.Gem, 200, 1));
        RouletteTableSO table = CreateTable(source);
        LogAssert.Expect(LogType.Warning, new Regex("많음"));

        // 실행: 경고를 검사한다.
        table.LogWarnings();

        // 확인: 그 경고 하나만 남아야 한다.
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 항목이_4개면_적음_경고만_한_번_남는다()
    {
        // 준비: 4개 항목. 3번 수량 -5, 4번 수량 0을 포함해도 수량 경고는 없다.
        List<RouletteSlot> source = CreatePlanSlots().GetRange(0, 4);
        source[3] = new RouletteSlot(CurrencyType.Gem, -5, 12);
        RouletteTableSO table = CreateTable(source);
        LogAssert.Expect(LogType.Warning, new Regex("적음"));

        // 실행: 경고를 검사한다.
        table.LogWarnings();

        // 확인: 그 경고 하나만 남아야 한다.
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 가중치가_음수면_경고가_한_번_남는다()
    {
        // 준비: 2번 칸 가중치 -10.
        List<RouletteSlot> source = CreatePlanSlots();
        source[2] = new RouletteSlot(CurrencyType.Gem, 3, -10);
        RouletteTableSO table = CreateTable(source);
        LogAssert.Expect(LogType.Warning, new Regex("가중치"));

        // 실행: 경고를 검사한다.
        table.LogWarnings();

        // 확인: 그 경고 하나만 남아야 한다.
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void 가중치_합이_0이면_경고가_한_번_남는다()
    {
        // 준비: 6칸 모두 가중치 0.
        List<RouletteSlot> source = new List<RouletteSlot>();
        for (int i = 0; i < 6; i++)
        {
            source.Add(new RouletteSlot(CurrencyType.Gem, i + 1, 0));
        }

        RouletteTableSO table = CreateTable(source);
        LogAssert.Expect(LogType.Warning, new Regex("합이 0"));

        // 실행: 경고를 검사한다.
        table.LogWarnings();

        // 확인: 그 경고 하나만 남아야 한다.
        LogAssert.NoUnexpectedReceived();
    }
}
