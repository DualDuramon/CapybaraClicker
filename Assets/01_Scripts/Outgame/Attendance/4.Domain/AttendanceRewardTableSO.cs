using System;
using System.Collections.Generic;
using UnityEngine;

// 1~7일차 출석 보상을 들고 있는 ScriptableObject. Create 메뉴에서 에셋을 만들고 Inspector에서 채운다.
[CreateAssetMenu(fileName = "AttendanceRewardTable", menuName = "Capybara/Attendance Reward Table")]
public class AttendanceRewardTableSO : ScriptableObject
{
    private const int DayCount = 7;

    [SerializeField] private List<AttendanceReward> _rewards = new List<AttendanceReward>();

    public IReadOnlyList<AttendanceReward> Rewards => _rewards;

    // 테이블이 출석 규칙(7줄, 골드·젬만, 양은 0보다 큰 유한한 수)에 맞는지 검사한다.
    public void Validate()
    {
        // 하루에 한 줄씩, 한 바퀴인 7줄이 있어야 한다.
        int count = _rewards == null ? 0 : _rewards.Count;
        if (count != DayCount)
        {
            throw new InvalidOperationException($"AttendanceRewardTable은 {DayCount}줄이어야 합니다. 지금 줄 수: {count}");
        }

        for (int i = 0; i < _rewards.Count; i++)
        {
            // 목록 위치는 0부터, 일차는 1부터 센다.
            int day = i + 1;
            AttendanceReward reward = _rewards[i];

            // 비어 있는 줄은 보상을 줄 수 없다.
            if (reward == null)
            {
                throw new InvalidOperationException($"AttendanceRewardTable의 {day}일차 보상이 비어 있습니다.");
            }

            // 출석 보상은 골드나 젬만 준다.
            if (reward.CurrencyType != CurrencyType.Gold && reward.CurrencyType != CurrencyType.Gem)
            {
                throw new InvalidOperationException($"AttendanceRewardTable의 {day}일차 재화 종류는 골드나 젬이어야 합니다: {reward.CurrencyType}");
            }

            // 양은 0보다 큰 유한한 수여야 한다. NaN도 걸러지도록 "맞는 경우"를 기준으로 검사한다.
            if (!(reward.Amount > 0) || !double.IsFinite(reward.Amount))
            {
                throw new InvalidOperationException($"AttendanceRewardTable의 {day}일차 양은 0보다 큰 유한한 수여야 합니다: {reward.Amount}");
            }
        }
    }

    // n일차(1~7)의 보상을 재화 값으로 돌려준다.
    public Currency GetReward(int day)
    {
        // 1~7일차 밖이면 줄 보상이 없다.
        if (day < 1 || day > DayCount)
        {
            throw new ArgumentOutOfRangeException(nameof(day), day, $"일차는 1부터 {DayCount}까지여야 합니다.");
        }

        // 1부터 세는 일차를 0부터 세는 목록 위치로 바꿔 읽는다.
        return _rewards[day - 1].ToCurrency();
    }
}
