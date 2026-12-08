using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 출석 보상 테이블(AttendanceRewardTableSO)의 검사 규칙과 일차별 보상 읽기를 확인하는 테스트.
public class AttendanceRewardTableSOTests
{
    // 테스트마다 만든 테이블. TearDown에서 지운다.
    private readonly List<AttendanceRewardTableSO> _createdTables = new List<AttendanceRewardTableSO>();

    [TearDown]
    public void TearDown()
    {
        // 만든 ScriptableObject를 모두 지운다.
        foreach (AttendanceRewardTableSO table in _createdTables)
        {
            UnityEngine.Object.DestroyImmediate(table);
        }

        _createdTables.Clear();
    }

    // 기획 테이블 7줄: 젬 10, 젬 10, 골드 100, 골드 100, 골드 200, 젬 10, 젬 30.
    private static List<AttendanceReward> CreatePlanRewards()
    {
        return new List<AttendanceReward>
        {
            AttendanceRewardTests.CreateReward(CurrencyType.Gem, 10),
            AttendanceRewardTests.CreateReward(CurrencyType.Gem, 10),
            AttendanceRewardTests.CreateReward(CurrencyType.Gold, 100),
            AttendanceRewardTests.CreateReward(CurrencyType.Gold, 100),
            AttendanceRewardTests.CreateReward(CurrencyType.Gold, 200),
            AttendanceRewardTests.CreateReward(CurrencyType.Gem, 10),
            AttendanceRewardTests.CreateReward(CurrencyType.Gem, 30),
        };
    }

    // 주어진 줄로 테이블을 만든다. null 줄과 NaN을 넣을 수 있도록 JSON 대신 리플렉션으로 채운다.
    private AttendanceRewardTableSO CreateTable(List<AttendanceReward> rewards)
    {
        AttendanceRewardTableSO table = ScriptableObject.CreateInstance<AttendanceRewardTableSO>();
        typeof(AttendanceRewardTableSO)
            .GetField("_rewards", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(table, rewards);
        _createdTables.Add(table);
        return table;
    }

    [Test]
    public void 기획_테이블이면_예외_없이_끝난다()
    {
        // 준비: 기획 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(CreatePlanRewards());

        // 실행·확인: 검사가 예외 없이 끝나야 한다.
        Assert.DoesNotThrow(() => table.Validate());
    }

    [Test]
    public void 기획_테이블이면_넣은_순서대로_7줄을_돌려준다()
    {
        // 준비: 기획 테이블을 만들고 넣은 줄을 적어 둔다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행: 줄 목록을 읽는다.
        IReadOnlyList<AttendanceReward> result = table.Rewards;

        // 확인: 넣은 7줄이 같은 순서로 나와야 한다.
        Assert.That(result, Is.EqualTo(rewards));
    }

    [Test]
    public void 기획_테이블에서_day_1이면_new_Currency_CurrencyType_Gem_10_이다()
    {
        // 준비: 기획 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(CreatePlanRewards());

        // 실행: 1일차 보상을 읽는다.
        Currency reward = table.GetReward(1);

        // 확인: 젬 10이어야 한다.
        Assert.That(reward, Is.EqualTo(new Currency(CurrencyType.Gem, 10)));
    }

    [Test]
    public void 기획_테이블에서_day_5이면_new_Currency_CurrencyType_Gold_200_이다()
    {
        // 준비: 기획 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(CreatePlanRewards());

        // 실행: 5일차 보상을 읽는다.
        Currency reward = table.GetReward(5);

        // 확인: 골드 200이어야 한다.
        Assert.That(reward, Is.EqualTo(new Currency(CurrencyType.Gold, 200)));
    }

    [Test]
    public void 기획_테이블에서_day_7이면_new_Currency_CurrencyType_Gem_30_이다()
    {
        // 준비: 기획 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(CreatePlanRewards());

        // 실행: 7일차 보상을 읽는다.
        Currency reward = table.GetReward(7);

        // 확인: 젬 30이어야 한다.
        Assert.That(reward, Is.EqualTo(new Currency(CurrencyType.Gem, 30)));
    }

    [Test]
    public void 한_줄의_양이_double_Epsilon_0보다_큰_가장_작은_수_이면_예외_없이_끝난다()
    {
        // 준비: 기획 테이블의 1일차 양을 0보다 큰 가장 작은 수로 바꾼다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[0] = AttendanceRewardTests.CreateReward(CurrencyType.Gem, double.Epsilon);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행·확인: 검사가 예외 없이 끝나야 한다.
        Assert.DoesNotThrow(() => table.Validate());
    }

    [Test]
    public void 줄이_0개면_InvalidOperationException을_던진다()
    {
        // 준비: 빈 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(new List<AttendanceReward>());

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 기획_테이블에서_7일차_줄을_뺀_6줄이면_InvalidOperationException을_던진다()
    {
        // 준비: 기획 테이블에서 7일차 줄을 뺀다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards.RemoveAt(6);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 기획_테이블에_젬_10을_하나_더한_8줄이면_InvalidOperationException을_던진다()
    {
        // 준비: 기획 테이블에 젬 10 줄을 하나 더한다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards.Add(AttendanceRewardTests.CreateReward(CurrencyType.Gem, 10));
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void _3일차_줄이_null이면_InvalidOperationException을_던진다()
    {
        // 준비: 기획 테이블의 3일차 줄을 비운다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[2] = null;
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void _4일차_재화_종류가_CurrencyType_Ruby이면_InvalidOperationException을_던진다()
    {
        // 준비: 기획 테이블의 4일차 재화 종류를 루비로 바꾼다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[3] = AttendanceRewardTests.CreateReward(CurrencyType.Ruby, 100);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void _4일차_재화_종류가_CurrencyType_Length이면_InvalidOperationException을_던진다()
    {
        // 준비: 기획 테이블의 4일차 재화 종류를 개수용 Length로 바꾼다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[3] = AttendanceRewardTests.CreateReward(CurrencyType.Length, 100);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void _4일차_재화_종류가_CurrencyType_99이면_InvalidOperationException을_던진다()
    {
        // 준비: 기획 테이블의 4일차 재화 종류를 정의되지 않은 값 99로 바꾼다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[3] = AttendanceRewardTests.CreateReward((CurrencyType)99, 100);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void _4일차_재화_종류가_CurrencyType_Ruby이면_예외_메시지에_4_가_들어_있다()
    {
        // 준비: 기획 테이블의 4일차 재화 종류를 루비로 바꾼다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[3] = AttendanceRewardTests.CreateReward(CurrencyType.Ruby, 100);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행: 검사해서 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 메시지에 문제가 된 일차 "4"가 들어 있어야 한다.
        StringAssert.Contains("4", exception.Message);
    }

    [Test]
    public void _2일차_양이_0이면_InvalidOperationException을_던진다()
    {
        // 준비: 기획 테이블의 2일차 양을 0으로 바꾼다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[1] = AttendanceRewardTests.CreateReward(CurrencyType.Gem, 0);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void _2일차_양이_마이너스10이면_InvalidOperationException을_던진다()
    {
        // 준비: 기획 테이블의 2일차 양을 -10으로 바꾼다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[1] = AttendanceRewardTests.CreateReward(CurrencyType.Gem, -10);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void _2일차_양이_double_NaN이면_InvalidOperationException을_던진다()
    {
        // 준비: 기획 테이블의 2일차 양을 NaN으로 바꾼다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[1] = AttendanceRewardTests.CreateReward(CurrencyType.Gem, double.NaN);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void _2일차_양이_double_PositiveInfinity이면_InvalidOperationException을_던진다()
    {
        // 준비: 기획 테이블의 2일차 양을 양의 무한대로 바꾼다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[1] = AttendanceRewardTests.CreateReward(CurrencyType.Gem, double.PositiveInfinity);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 기획_테이블에서_day_0이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 기획 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(CreatePlanRewards());

        // 실행·확인: 0일차 보상을 읽으면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => table.GetReward(0));
    }

    [Test]
    public void 기획_테이블에서_day_8이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 기획 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(CreatePlanRewards());

        // 실행·확인: 8일차 보상을 읽으면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => table.GetReward(8));
    }

    [Test]
    public void _rewards_목록이_null이면_InvalidOperationException을_던진다()
    {
        // 준비: 줄 목록 자체가 없는 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(null);

        // 실행·확인: 검사하면 예외가 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 기획_테이블에서_day_마이너스1이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 기획 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(CreatePlanRewards());

        // 실행·확인: -1일차 보상을 읽으면 범위 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => table.GetReward(-1));
    }

    [Test]
    public void _3일차_줄이_null이면_예외_메시지에_3일차가_들어_있다()
    {
        // 준비: 기획 테이블의 3일차 줄을 비운다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[2] = null;
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행: 검사해서 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 메시지에 문제가 된 일차가 적혀 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
    }

    [Test]
    public void _4일차_재화_종류가_CurrencyType_Ruby이면_예외_메시지에_4일차와_Ruby가_둘_다_들어_있다()
    {
        // 준비: 기획 테이블의 4일차 재화 종류를 루비로 바꾼다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[3] = AttendanceRewardTests.CreateReward(CurrencyType.Ruby, 100);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행: 검사해서 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 메시지에 문제가 된 일차와 종류가 둘 다 적혀 있어야 한다.
        Assert.That(exception.Message, Does.Contain("4일차").And.Contain("Ruby"));
    }

    [Test]
    public void _2일차_양이_0이면_예외_메시지에_2일차와_0이_둘_다_들어_있다()
    {
        // 준비: 기획 테이블의 2일차 양을 0으로 바꾼다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards[1] = AttendanceRewardTests.CreateReward(CurrencyType.Gem, 0);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행: 검사해서 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 메시지에 문제가 된 일차와 잘못된 양이 둘 다 적혀 있어야 한다. 양은 메시지 끝의 ": 0"으로 본다.
        Assert.That(exception.Message, Does.Contain("2일차").And.EndWith(": 0"));
    }

    [Test]
    public void 기획_테이블에서_7일차_줄을_뺀_6줄이면_예외_메시지에_6이_들어_있다()
    {
        // 준비: 기획 테이블에서 7일차 줄을 뺀다.
        List<AttendanceReward> rewards = CreatePlanRewards();
        rewards.RemoveAt(6);
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행: 검사해서 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 메시지에 지금 줄 수가 적혀 있어야 한다. 줄 수는 메시지 끝의 ": 6"으로 본다.
        Assert.That(exception.Message, Does.EndWith(": 6"));
    }
}
