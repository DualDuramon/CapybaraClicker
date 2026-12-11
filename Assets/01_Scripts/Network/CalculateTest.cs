using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class CalculateTest : MonoBehaviour
{
    [SerializeField] private string _url = "http://10.20.0.15:8000/calculate";
    [SerializeField] private string _oper = "add";
    [SerializeField] private int _number1 = 10;
    [SerializeField] private int _number2 = 20;


    private void Start()
    {
        StartCoroutine(GetCalculate());
    }

    private IEnumerator GetCalculate()
    {
        string finalUrl = $"{_url}/{_oper}?number1={_number1}&number2={_number2}";

        UnityWebRequest request = UnityWebRequest.Get(finalUrl);

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.Log($"계산 실패함");
            yield break;
        }

        Debug.Log(request.downloadHandler.text);

    }
}
