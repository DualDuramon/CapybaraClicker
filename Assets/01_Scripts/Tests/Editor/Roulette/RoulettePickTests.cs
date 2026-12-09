using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 룰렛 테이블의 뽑기(Pick)가 가중치 누적합에서 roll이 떨어진 칸을 고르고, 데이터 오류를 보정하는지 확인하는 테스트.
public class RoulettePickTests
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

    private RouletteTableSO CreateTable(List<RouletteSlot> slots)
    {
        RouletteTableSO table = ScriptableObject.CreateInstance<RouletteTableSO>();
        typeof(RouletteTableSO)
            .GetField("_slots", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(table, slots);
        _createdTables.Add(table);
        return table;
    }

    // 수량 1, 2, ... 이고 주어진 가중치를 가진 칸 목록.
    private static List<RouletteSlot> CreateSlots(params double[] weights)
    {
        List<RouletteSlot> slots = new List<RouletteSlot>();
        for (int i = 0; i < weights.Length; i++)
        {
            slots.Add(new RouletteSlot(CurrencyType.Gem, i + 1, weights[i]));
        }

        return slots;
    }

    [TestCase(0.0, 0)]
    [TestCase(0.3499, 0)]
    [TestCase(0.35, 1)]
    [TestCase(0.98, 5)]
    [TestCase(0.9999, 5)]
    public void 기획_데이터에서_roll로_뽑은_칸이_맞다(double roll, int expected)
    {
        // 준비: 가중치 35·25·20·12·6·2.
        RouletteTableSO table = CreateTable(CreateSlots(35, 25, 20, 12, 6, 2));

        // 실행·확인: 경계값이 다음 칸에 속해야 한다.
        Assert.That(table.Pick(roll), Is.EqualTo(expected));
    }

    [Test]
    public void roll이_1이상이어도_마지막_칸을_돌려준다()
    {
        // 준비: 기획 데이터.
        RouletteTableSO table = CreateTable(CreateSlots(35, 25, 20, 12, 6, 2));

        // 실행·확인: 범위를 넘어도 6칸 안의 칸이어야 한다.
        Assert.That(table.Pick(1.0), Is.EqualTo(5));
    }

    [Test]
    public void 음수_가중치_칸은_나오지_않고_0으로_보고_다시_나눈_구간대로_뽑힌다()
    {
        // 준비: 2번 칸 가중치를 -10으로 바꾼다. 합은 80이 된다.
        RouletteTableSO table = CreateTable(CreateSlots(35, 25, -10, 12, 6, 2));

        // 실행·확인: 원래 2번 칸 구간이던 0.65는 1번, 0.75는 3번이어야 한다.
        Assert.That(table.Pick(0.65), Is.EqualTo(1));
        Assert.That(table.Pick(0.75), Is.EqualTo(3));
        for (int i = 0; i < 1000; i++)
        {
            Assert.That(table.Pick(i / 1000.0), Is.Not.EqualTo(2));
        }
    }

    [Test]
    public void 항목이_4개면_빈_칸인_4번_5번은_한_번도_나오지_않는다()
    {
        // 준비: 4개 항목과 빈 칸 2개.
        RouletteTableSO table = CreateTable(CreateSlots(10, 10, 10, 10));

        // 실행·확인: 0부터 1 미만까지 고르게 넣어도 0~3번만 나와야 한다.
        for (int i = 0; i < 1000; i++)
        {
            int picked = table.Pick(i / 1000.0);
            Assert.That(picked, Is.InRange(0, 3));
        }
    }

    [TestCase(0.0, 0)]
    [TestCase(0.5, 3)]
    [TestCase(0.99, 5)]
    public void 가중치_합이_0이면_6칸을_같은_확률로_뽑는다(double roll, int expected)
    {
        // 준비: 6칸 모두 가중치 0.
        RouletteTableSO table = CreateTable(CreateSlots(0, 0, 0, 0, 0, 0));

        // 실행·확인
        Assert.That(table.Pick(roll), Is.EqualTo(expected));
    }

    [Test]
    public void 항목이_3개이고_가중치_합이_0이면_0에서_2번_칸만_같은_확률로_나온다()
    {
        // 준비: 3개 항목, 가중치 모두 0.
        RouletteTableSO table = CreateTable(CreateSlots(0, 0, 0));

        // 실행: roll을 고르게 1000번 넣고 칸별로 센다.
        int[] counts = new int[6];
        for (int i = 0; i < 1000; i++)
        {
            counts[table.Pick(i / 1000.0)]++;
        }

        // 확인: 0~2번만 나오고 각각 약 1/3이어야 한다.
        Assert.That(counts[3] + counts[4] + counts[5], Is.EqualTo(0));
        for (int i = 0; i < 3; i++)
        {
            Assert.That(counts[i], Is.InRange(330, 340));
        }
    }

    [Test]
    public void 항목이_없으면_마이너스1이다()
    {
        // 준비: 빈 목록.
        RouletteTableSO table = CreateTable(new List<RouletteSlot>());

        // 실행·확인
        Assert.That(table.Pick(0.5), Is.EqualTo(-1));
    }

    [Test]
    public void 수량이_음수나_0인_칸도_가중치대로_뽑힌다()
    {
        // 준비: 0번 수량 -5, 1번 수량 0인 벌칙 칸.
        List<RouletteSlot> slots = CreateSlots(50, 50);
        slots[0] = new RouletteSlot(CurrencyType.Gem, -5, 50);
        slots[1] = new RouletteSlot(CurrencyType.Gem, 0, 50);
        RouletteTableSO table = CreateTable(slots);

        // 실행·확인: 벌칙 칸도 일반 칸처럼 뽑혀야 한다.
        Assert.That(table.Pick(0.1), Is.EqualTo(0));
        Assert.That(table.Pick(0.6), Is.EqualTo(1));
    }
}
