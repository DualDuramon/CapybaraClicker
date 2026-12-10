using UnityEngine;

// 오늘 출석 보상을 받는 일(출석 기록 + 재화 지급)을 맡는 유스케이스. 기록을 먼저 하고 지급을 나중에 한다(ADR-5).
public class ClaimAttendanceRewardUseCase
{
    // 상태가 Claimable이고, 받을 칸의 보상을 더해도 해당 재화 잔액이 유한한지 확인한다.
    public bool CanExecute()
    {
        // 오늘 받을 수 있는 상태가 아니면 실행할 수 없다.
        AttendanceManager attendance = AttendanceManager.Instance;
        if (attendance == null || !attendance.IsReady || attendance.GetStatus() != AttendanceStatus.Claimable)
        {
            return false;
        }

        // 받을 칸의 보상을 읽어, 더한 잔액이 표현 범위를 넘지 않는지 확인한다.
        Currency reward = GetNextReward();
        double balance = CurrencyManager.Instance.Get(reward.Type).Amount;
        return double.IsFinite(balance + reward.Amount);
    }

    // CanExecute 다시 확인 → 받을 칸 보상 읽기 → TryClaim → TryAddCurrency. 실패하면 false.
    public bool Execute()
    {
        // 실행할 수 없으면 아무것도 바꾸지 않는다.
        if (!CanExecute())
        {
            return false;
        }

        // 기록하기 전에 받을 칸의 보상을 먼저 읽어 둔다. 기록하면 받을 칸이 바뀐다.
        Currency reward = GetNextReward();

        // 출석을 먼저 기록한다. 앱이 꺼져도 같은 칸을 두 번 받지 않게 하려는 순서다.
        if (!AttendanceManager.Instance.TryClaim())
        {
            return false;
        }

        // 기록한 뒤 재화를 준다. CanExecute가 미리 걸렀으므로 실패하면 정상이 아니라서 오류를 남긴다.
        if (!CurrencyManager.Instance.TryAddCurrency(reward.Type, reward.Amount))
        {
            Debug.LogError($"출석은 기록했지만 재화 지급에 실패했습니다. ({reward.Type}, {reward.Amount})");
            return false;
        }

        return true;
    }

    // 지금 받을 칸의 보상.
    private Currency GetNextReward()
    {
        // 받을 칸 번호를 구해 그 칸의 보상을 읽는다.
        return AttendanceManager.Instance.GetReward(AttendanceManager.Instance.GetNextDay());
    }
}
