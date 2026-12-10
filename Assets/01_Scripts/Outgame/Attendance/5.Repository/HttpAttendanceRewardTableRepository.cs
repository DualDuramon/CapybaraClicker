using System;
using System.Collections;
using UnityEngine.Networking;

// HTTP 서버에서 출석 보상 CSV를 다운로드한다.
public sealed class HttpAttendanceRewardTableRepository : IAttendanceRewardTableRepository
{
    private const int TimeoutSeconds = 10;

    private readonly string _url;

    public HttpAttendanceRewardTableRepository(string url)
    {
        _url = url;
    }

    public IEnumerator Load(Action<string> onSuccess, Action<string> onFailure)
    {
        // 요청을 만들기 전에 HTTP 또는 HTTPS 주소인지 검사한다.
        if (!Uri.TryCreate(_url, UriKind.Absolute, out Uri url) ||
            (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
        {
            onFailure("유효한 HTTP 또는 HTTPS 주소가 필요합니다.");
            yield break;
        }

        // 타임아웃을 적용하고 응답을 비동기로 기다린다.
        using UnityWebRequest request = UnityWebRequest.Get(url);
        request.timeout = TimeoutSeconds;
        UnityWebRequestAsyncOperation operation;
        try
        {
            operation = request.SendWebRequest();
        }
        catch (InvalidOperationException exception)
        {
            onFailure(exception.Message);
            yield break;
        }

        yield return operation;

        // HTTP 오류나 연결 실패는 원인만 전달하고, 성공하면 CSV 본문을 넘긴다.
        if (request.result != UnityWebRequest.Result.Success)
        {
            onFailure($"HTTP {request.responseCode} {request.error}");
            yield break;
        }

        onSuccess(request.downloadHandler.text);
    }
}
