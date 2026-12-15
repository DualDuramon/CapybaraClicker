using UnityEngine;

// AttendanceReward, AttendanceRewardTableDTO는 Outgame/Attendance/4.Domain/AttendanceRewardTableDTO.cs로 옮겼다.
public class RewardTableTest : MonoBehaviour
{
    private async void Start()
    {

        ServerResponse response = await ServerAPI.GetAsync("/table/attendance_reward");

        AttendanceRewardTableDTO table = JsonUtility.FromJson<AttendanceRewardTableDTO>(response.Body);
        foreach (AttendanceReward reward in table.rewards)
        {
            Debug.Log("------------------------");
            Debug.Log($"{reward.type}: {reward.amount}");
        }

        Debug.Log(response.Body);
    }
}