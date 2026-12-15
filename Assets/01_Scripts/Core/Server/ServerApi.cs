//게임 API 서버에 요청을 보내고 응답(Server Response)를 반환하는 정적 클래스
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public static class ServerAPI
{
    private const string BaseUrl = "http://127.0.0.1:8000";

    public async static Task<ServerResponse> GetAsync(string path)
    {
        //주소와 경로를 합쳐서 최종 주소를 만든다.
        string finalUrl = BaseUrl + path;

        using (UnityWebRequest request = UnityWebRequest.Get(finalUrl))
        {
            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"서버 요청에 실패했습니다.: {path}, {request.error}");
            }

            return new ServerResponse(request.responseCode, request.downloadHandler.text);
        }
    }
}