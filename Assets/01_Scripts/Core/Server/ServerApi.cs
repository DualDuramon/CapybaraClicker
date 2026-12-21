//게임 API 서버에 요청을 보내고 응답(Server Response)를 반환하는 정적 클래스
using Cysharp.Threading.Tasks;
using System;
using UnityEngine;
using UnityEngine.Networking;

public static class ServerAPI
{
    private const string BaseUrl = "http://127.0.0.1:8000";
    //private const string BaseUrl = "https://time.google.com";

    // 유니테스크
    // 클래스 대신 구조체를 씀으로써 매번 힙 할당 X
    // 유니티 이벤트 사이클에 맞춘 여러 추가 비동기 함수들이 있음.
    // Task<T>마냥 함수의 시간이 오래걸리는 작업(네트워크 송수신 등)에 쓰인다.
    public static async UniTask<ServerResponse> GetAsync(string path, string token = null)
    {
        //주소와 경로를 합쳐서 최종 주소를 만든다.
        string finalUrl = BaseUrl + path;

        using (UnityWebRequest request = UnityWebRequest.Get(finalUrl))
        {
            try
            {
                if (!string.IsNullOrEmpty(token))
                {
                    request.SetRequestHeader("Authorization", "Bearer " + token); //헤더에 인증 영역에 토큰값 추가. 띄어쓰기 중요
                }
                await request.SendWebRequest().ToUniTask();

            }
            catch (Exception)
            {
                Debug.LogError($"서버 요청에 실패했습니다.: {path}, {request.error}");
            }

            return new ServerResponse(request.responseCode, request.downloadHandler.text);
        }
    }

    public static async UniTask<ServerResponse> PostAsync(string path, string json, string token = null)
    {
        string finalUrl = BaseUrl + path;

        using (UnityWebRequest request = UnityWebRequest.Post(finalUrl, json, "application/json"))
        {
            try
            {
                if (!string.IsNullOrEmpty(token))
                {
                    request.SetRequestHeader("Authorization", "Bearer " + token); //헤더에 인증 영역에 토큰값 추가. 띄어쓰기 중요
                }

                await request.SendWebRequest();
            }
            catch (Exception)
            {
                Debug.LogError($"서버 요청에 실패했습니다.: {path}, {request.error}");
            }

            return new ServerResponse(request.responseCode, request.downloadHandler.text);
        }
    }
}