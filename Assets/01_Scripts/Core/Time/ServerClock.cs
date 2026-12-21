using Cysharp.Threading.Tasks;
using System;
using UnityEngine;

public static class ServerClock
{
    private static DateTime _serverTime;
    public static DateTime Now => _serverTime.AddSeconds(Time.realtimeSinceStartupAsDouble - _receivedAt);

    //서버로부터 언제 시간을 벌어왔는지
    private static double _receivedAt;

    public static async UniTask SyncAsync()
    {
        ServerResponse res = await ServerAPI.GetAsync("/time");

        ServerTime serverTime = JsonUtility.FromJson<ServerTime>(res.Body);

        _receivedAt = Time.realtimeSinceStartupAsDouble; // 유니티에서 게임이 시작되고 몇초 지났는지 반환
        _serverTime = DateTime.Parse(serverTime.now);
    }
}
