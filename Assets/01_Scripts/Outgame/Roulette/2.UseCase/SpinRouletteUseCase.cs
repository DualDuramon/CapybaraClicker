using System.Collections.Generic;
using UnityEngine;

// 룰렛을 한 번 돌리는 일(칸 뽑기 + 횟수 차감 + 젬 지급)을 맡는 유스케이스. 기록을 먼저 하고 지급을 나중에 한다.
public class SpinRouletteUseCase
{
    // 상태가 Spinnable이고 뽑을 칸이 하나 이상 있는지 확인한다.
    public bool CanExecute()
    {
        // 오늘 돌릴 수 있는 상태가 아니면 실행할 수 없다.
        if (RouletteManager.Instance.GetStatus() != RouletteStatus.Spinnable)
        {
            return false;
        }

        // 빈 칸이 아닌 칸이 하나라도 있어야 뽑을 수 있다.
        IReadOnlyList<RouletteSlot> slots = RouletteManager.Instance.GetSlots();
        for (int i = 0; i < slots.Count; i++)
        {
            if (!slots[i].IsEmpty)
            {
                return true;
            }
        }

        return false;
    }

    // CanExecute 다시 확인 → Draw → TryConsume → 양수면 TryAddCurrency → 결과 반환. 실패하면 아무것도 바꾸지 않고 실패 결과를 돌려준다.
    public RouletteSpinResult Execute()
    {
        // 실행할 수 없으면 아무것도 바꾸지 않는다.
        if (!CanExecute())
        {
            return RouletteSpinResult.Fail();
        }

        // 칸을 먼저 뽑는다. 상태는 바뀌지 않는다.
        int slotIndex = RouletteManager.Instance.Draw();
        if (slotIndex < 0)
        {
            return RouletteSpinResult.Fail();
        }

        // 횟수를 먼저 차감하고 저장한다. 앱이 꺼져도 같은 회전을 다시 받지 못하게 하려는 순서다.
        if (!RouletteManager.Instance.TryConsume())
        {
            return RouletteSpinResult.Fail();
        }

        // 양수 수량이면 젬을 준다. 0과 음수는 이 단계에서 반영하지 않는다.
        double amount = RouletteManager.Instance.GetSlots()[slotIndex].Amount;
        double applied = 0;
        if (amount > 0)
        {
            if (CurrencyManager.Instance.TryAddCurrency(CurrencyType.Gem, amount))
            {
                applied = amount;
            }
            else
            {
                Debug.LogError($"룰렛 횟수는 차감했지만 젬 지급에 실패했습니다. (slot {slotIndex}, {amount})");
            }
        }

        // 칸 번호와 실제로 바뀐 양을 돌려준다.
        return new RouletteSpinResult(true, slotIndex, applied);
    }
}
