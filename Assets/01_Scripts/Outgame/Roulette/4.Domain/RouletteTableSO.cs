using System;
using System.Collections.Generic;
using UnityEngine;

// 룰렛 6칸의 기획 값을 들고 있는 ScriptableObject. 데이터 오류는 예외 대신 경고를 남기고 보정해서 쓴다(출석 테이블과 반대 정책).
[CreateAssetMenu(fileName = "RouletteTable", menuName = "Capybara/Roulette Table")]
public class RouletteTableSO : ScriptableObject
{
    public const int SlotCount = 6;

    [SerializeField] private List<RouletteSlot> _slots = new List<RouletteSlot>();

    // 항상 6칸을 돌려준다. 6개를 넘는 항목은 버리고, 모자라거나 비어 있는 항목은 빈 칸으로 채우며, 음수·NaN 가중치는 0으로 본다.
    public IReadOnlyList<RouletteSlot> GetSlots()
    {
        RouletteSlot[] result = new RouletteSlot[SlotCount];
        int count = _slots == null ? 0 : _slots.Count;

        for (int i = 0; i < SlotCount; i++)
        {
            // 데이터가 없는 칸은 빈 칸이다.
            RouletteSlot source = i < count ? _slots[i] : null;
            if (source == null)
            {
                result[i] = RouletteSlot.CreateEmpty();
                continue;
            }

            // 가중치가 0보다 큰 유한한 수가 아니면 0으로 보고, 원본은 건드리지 않게 새 칸으로 만든다.
            double weight = source.Weight > 0 && double.IsFinite(source.Weight) ? source.Weight : 0;
            result[i] = new RouletteSlot(source.CurrencyType, source.Amount, weight);
        }

        return result;
    }

    // roll(0 이상 1 미만)이 떨어진 칸 번호를 돌려준다. 음수 가중치는 0으로 보고 빈 칸은 뽑지 않는다. 가중치 합이 0이면 빈 칸을 뺀 칸끼리 같은 확률이고, 칸이 하나도 없으면 -1이다.
    public int Pick(double roll)
    {
        // 보정한 6칸에서 빈 칸이 아닌 칸의 수와 가중치 합을 구한다.
        IReadOnlyList<RouletteSlot> slots = GetSlots();
        int filledCount = 0;
        double totalWeight = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (!slots[i].IsEmpty)
            {
                filledCount++;
                totalWeight += slots[i].Weight;
            }
        }

        // 뽑을 칸이 없으면 -1이다.
        if (filledCount == 0)
        {
            return -1;
        }

        // roll은 0 이상 1 미만으로 맞춘다.
        if (!(roll >= 0))
        {
            roll = 0;
        }
        else if (roll >= 1)
        {
            roll = 0.9999999999999999;
        }

        // 가중치 합이 0이면 빈 칸을 뺀 칸끼리 같은 확률로 고른다.
        if (totalWeight <= 0)
        {
            int target = Math.Min((int)Math.Floor(roll * filledCount), filledCount - 1);
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].IsEmpty)
                {
                    continue;
                }

                if (target == 0)
                {
                    return i;
                }

                target--;
            }
        }

        // 가중치의 누적합에서 roll * 합이 처음으로 누적합 미만이 되는 칸을 고른다. 경계값은 다음 칸에 속한다.
        double point = roll * totalWeight;
        double cumulative = 0;
        int lastPositive = -1;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].IsEmpty || slots[i].Weight <= 0)
            {
                continue;
            }

            cumulative += slots[i].Weight;
            lastPositive = i;
            if (point < cumulative)
            {
                return i;
            }
        }

        // 부동소수점 오차로 끝까지 못 골랐으면 가중치가 있는 마지막 칸이다.
        return lastPositive;
    }

    // 스펙의 "데이터 오류" 표에 해당하면 경고를 남긴다. 수량이 0이나 음수인 칸은 벌칙 칸이라 경고하지 않는다.
    public void LogWarnings()
    {
        int count = _slots == null ? 0 : _slots.Count;

        // 항목 수가 6개와 다르면 알린다.
        if (count > SlotCount)
        {
            Debug.LogWarning($"RouletteTable 항목이 {SlotCount}개보다 많음: {count}개. 앞의 {SlotCount}개만 쓴다.");
        }
        else if (count < SlotCount)
        {
            Debug.LogWarning($"RouletteTable 항목이 {SlotCount}개보다 적음: {count}개. 빈 칸은 당첨되지 않는다.");
        }

        // 쓰는 앞 6개 항목만 검사한다.
        int usedCount = Mathf.Min(count, SlotCount);
        double totalWeight = 0;
        int filledCount = 0;
        for (int i = 0; i < usedCount; i++)
        {
            RouletteSlot slot = _slots[i];

            // 비어 있는 항목은 빈 칸으로 쓴다.
            if (slot == null)
            {
                Debug.LogWarning($"RouletteTable의 {i}번 항목이 비어 있다. 빈 칸으로 쓴다.");
                continue;
            }

            // 음수, NaN, 무한대 가중치는 0으로 본다.
            if (!(slot.Weight >= 0) || !double.IsFinite(slot.Weight))
            {
                Debug.LogWarning($"RouletteTable의 {i}번 가중치가 0 이상의 유한한 수가 아니다: {slot.Weight}. 0으로 본다.");
            }
            else
            {
                totalWeight += slot.Weight;
            }

            filledCount++;
        }

        // 칸이 있는데 가중치 합이 0이면 같은 확률로 뽑는다.
        if (filledCount > 0 && totalWeight <= 0)
        {
            Debug.LogWarning("RouletteTable의 가중치 합이 0이다. 빈 칸을 뺀 칸끼리 같은 확률로 뽑는다.");
        }
    }
}
