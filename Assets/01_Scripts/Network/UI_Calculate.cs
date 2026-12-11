using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

public class UI_Calculate : MonoBehaviour
{
    [SerializeField] private string _url = "http://10.20.0.15:8000/calculate";

    [SerializeField] private TextMeshProUGUI _resultText;
    [SerializeField] private TMP_InputField _input1;
    [SerializeField] private TMP_InputField _input2;


    public void StartCalculate(string oper)
    {

        StartCoroutine(GetCalculate(oper));
    }

    private IEnumerator GetCalculate(string oper)
    {
        int number1 = int.Parse(_input1.text);
        int number2 = int.Parse(_input2.text);

        if (oper == "div" && number2 == 0)
        {
            RefreshText("0으로 나눌 수 없습니다.");
            yield break;
        }

        string finalUrl = $"{_url}/{oper}?number1={number1}&number2={number2}";

        UnityWebRequest request = UnityWebRequest.Get(finalUrl);

        Debug.Log($"{finalUrl}");
        RefreshText("Calculating...");
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.Log($"{gameObject.name}: 계산 실패함");
            yield break;
        }

        RefreshText(request.downloadHandler.text);
    }


    private void RefreshText(string text)
    {
        _resultText.text = text;
    }
}
