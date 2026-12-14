using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

//Calculate/Add가 반환해주는 Json <-> Class 직렬화 객체
[System.Serializable]
public class CalculateResult
{
    // JsonUtility는 필드 이름이 JSON 키와 대소문자까지 같아야 읽는다 (서버 키: "result")
    public float result;
}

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

        //1. 결과값을 네트워크를 받아오고 호출과 결과값을 기다릴 수 있고 UI와 분리할 수 있다.
        string result = await GetCalculateAsync(number1, number2, type);


        /* 이 키값으로 문자열 사용 방식은 빠르게 테스트 할 때 좋지만, 결국 오타를 유발함.
        string jsonText = result;
        JObject json = JObject.Parse(jsonText);
        RefreshText(json["result"].ToString());
        */

        CalculateResult calculateResult = JsonUtility.FromJson<CalculateResult>(result);
        RefreshText(calculateResult.result.ToString());
    }

    private async Task<string> GetCalculateAsync(int number1, int number2, OperationType type)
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
        await request.SendWebRequest(); //처음에는 Task<T>가 반환되고 이게 밖의 await 키워드에 걸린다. 그 후 여기서 Task<T>의 결과(T)가 반환되고 나서 밖으로 반환되는 구조.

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