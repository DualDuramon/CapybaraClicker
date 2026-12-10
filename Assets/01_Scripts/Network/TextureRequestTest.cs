using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class TextureRequestTest : MonoBehaviour
{
    [SerializeField] private string _url = "https://www.naver.com";
    [SerializeField] private RawImage _rawImage;


    private void Start()
    {
        StartCoroutine(GetText());
    }

    private IEnumerator GetText()
    {
        // Http(hyper text transfer protocol) 웹 서버는 요청(request)를 보내면 응답(response)를 주는 약속을 가지고 있다,


        //1. 주소로 보낼 요청 객체를 만든다.
        UnityWebRequest request = UnityWebRequestTexture.GetTexture(_url);

        //2. 요청을 보내고 응답을 비동기로 기다린다.(함수를 실행한다.)
        yield return request.SendWebRequest();

        //3. 요청이 실패하면 이유를 확인한다.
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"텍스트를 받지 못함 : {request.result}, {request.error}");
            yield break;
        }

        //응답의 데이터를 확인한다.
        Debug.Log(request.downloadHandler.text);
        _rawImage.texture = DownloadHandlerTexture.GetContent(request);

        Debug.Log(_rawImage.texture.width + " x " + _rawImage.texture.height);

        _rawImage.SetNativeSize();
    }
}