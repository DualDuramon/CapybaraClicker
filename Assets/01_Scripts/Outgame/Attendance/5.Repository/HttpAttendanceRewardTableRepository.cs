using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 게임 서버에서 출석 보상 테이블 JSON을 비동기로 받아 DTO로 바꾼다. 요청은 ServerAPI에 맡긴다.
public sealed class HttpAttendanceRewardTableRepository : IAttendanceRewardTableRepository
{
    private const string Path = "/table/attendance_reward";

    public async UniTask<AttendanceRewardTableDTO> LoadAsync()
    {
        // 서버에 테이블을 요청한다.
        ServerResponse response = await ServerAPI.GetAsync(Path);

        // ServerAPI는 실패해도 예외를 던지지 않으므로, 상태 코드를 보고 실패를 예외로 알린다. 연결 실패는 상태 코드 0이다.
        if (!response.IsSuccess)
        {
            throw new InvalidOperationException($"HTTP {response.StatusCode} {Path}");
        }

        // 본문 JSON을 DTO로 바꾼다. 빈 본문이면 DTO가 없으므로 실패로 본다.
        AttendanceRewardTableDTO dto = JsonUtility.FromJson<AttendanceRewardTableDTO>(response.Body);
        if (dto == null)
        {
            throw new FormatException("출석 보상 JSON 본문이 비어 있습니다.");
        }

        return dto;
    }
}
