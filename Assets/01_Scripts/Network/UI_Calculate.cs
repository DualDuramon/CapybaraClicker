using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class UI_Calculate : MonoBehaviour
{
    public enum OperationType
    {
        Add,
        Sub,
        Mul,
        Div
    }

    [SerializeField] private string _url = "http://10.20.0.15:8000/calculate";

    [SerializeField] private TextMeshProUGUI _resultText;
    [SerializeField] private TMP_InputField _input1;
    [SerializeField] private TMP_InputField _input2;

    [SerializeField] private Button _addButton;
    [SerializeField] private Button _subButton;
    [SerializeField] private Button _mulButton;
    [SerializeField] private Button _divButton;

    private void Awake()
    {
        _addButton.onClick.AddListener(() => StartCalculate(OperationType.Add));
        _subButton.onClick.AddListener(() => StartCalculate(OperationType.Sub));
        _mulButton.onClick.AddListener(() => StartCalculate(OperationType.Mul));
        _divButton.onClick.AddListener(() => StartCalculate(OperationType.Div));
    }

    public async void StartCalculate(OperationType type)
    {
        int number1 = int.Parse(_input1.text);
        int number2 = int.Parse(_input2.text);
        string result = await GetCalculate(number1, number1, type);

        RefreshText(result);
    }

    private async Task<string> GetCalculate(int number1, int number2, OperationType type)
    {

        if (type == OperationType.Div && number2 == 0)
        {
            RefreshText("0으로 나눌 수 없습니다.");
            return null;
        }

        string finalUrl = $"{_url}/{type.ToString().ToLower()}?number1={number1}&number2={number2}";

        UnityWebRequest request = UnityWebRequest.Get(finalUrl);

        Debug.Log($"{finalUrl}");
        RefreshText("Calculating...");
        await request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.Log($"{gameObject.name}: 계산 실패함");
            return null;
        }

        return request.downloadHandler.text;
    }


    private void RefreshText(string text)
    {
        _resultText.text = text;
    }
}
