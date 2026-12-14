using UnityEngine;
using UnityEngine.Networking;

// AttendanceReward, AttendanceRewardTableDTO는 Outgame/Attendance/4.Domain/AttendanceRewardTableDTO.cs로 옮겼다.
public class RewardTableTest : MonoBehaviour
{
    private async void Start()
    {
        using UnityWebRequest request = UnityWebRequest.Get("http://10.20.0.15:8000/table/attendance_reward");
        await request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"{name}: 보상 Json이 안넘어옴");
            return;
        }

        string jsonText = request.downloadHandler.text;

        AttendanceRewardTableDTO table = JsonUtility.FromJson<AttendanceRewardTableDTO>(jsonText);
        foreach (AttendanceReward reward in table.rewards)
        {
            Debug.Log("------------------------");
            Debug.Log($"{reward.type}: {reward.amount}");
        }

        Debug.Log(jsonText);
    }
}
