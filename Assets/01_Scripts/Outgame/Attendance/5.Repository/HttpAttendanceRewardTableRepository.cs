using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// HTTP 서버에서 출석 보상 테이블 JSON을 비동기로 받아 DTO로 바꾼다.
public sealed class HttpAttendanceRewardTableRepository : IAttendanceRewardTableRepository
{
    private const int TimeoutSeconds = 10;

    private readonly string _url;

    public HttpAttendanceRewardTableRepository(string url)
    {
        _url = url;
    }

    public async Task<AttendanceRewardTableDTO> LoadAsync()
    {
        // 요청을 만들기 전에 HTTP 또는 HTTPS 주소인지 검사한다.
        if (!Uri.TryCreate(_url, UriKind.Absolute, out Uri url) ||
            (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException("유효한 HTTP 또는 HTTPS 주소가 필요합니다.");
        }

        // 타임아웃을 적용하고 응답을 기다린다.
        using UnityWebRequest request = UnityWebRequest.Get(url);
        request.timeout = TimeoutSeconds;
        await request.SendWebRequest();

        // HTTP 오류나 연결 실패는 원인을 담아 알린다.
        if (request.result != UnityWebRequest.Result.Success)
        {
            throw new InvalidOperationException($"HTTP {request.responseCode} {request.error}");
        }

        // 본문 JSON을 DTO로 바꾼다. 빈 본문이면 DTO가 없으므로 실패로 본다.
        AttendanceRewardTableDTO dto = JsonUtility.FromJson<AttendanceRewardTableDTO>(request.downloadHandler.text);
        if (dto == null)
        {
            throw new FormatException("출석 보상 JSON 본문이 비어 있습니다.");
        }

        return dto;
    }
}
