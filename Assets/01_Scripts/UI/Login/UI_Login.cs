using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 로그인 화면에서 이메일·비밀번호 입력과 로그인 버튼 입력을 받고, 성공하면 로딩 화면을 보이며 GameScene을 여는 UI 클래스.
public class UI_Login : MonoBehaviour
{
    private const string GameSceneName = "GameScene";

    // 비동기 로딩은 allowSceneActivation이 false일 때 0.9에서 멈추므로, 0.9를 100%로 본다.
    private const float LoadProgressMax = 0.9f;

    [SerializeField] private TMP_InputField _emailInputField;
    [SerializeField] private TMP_InputField _passwordInputField;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private Button _loginButton;
    [SerializeField] private GameObject _loginPanel;
    [SerializeField] private GameObject _loadingPanel;
    [SerializeField] private Slider _progressSlider;
    [SerializeField] private TextMeshProUGUI _progressText;

    // 가입과 로그인을 한 번에 처리하는 유스케이스.
    private readonly LogInOrRegisterUseCase _logInOrRegisterUseCase = new LogInOrRegisterUseCase();

    // GameScene을 불러오는 중인지. 켜져 있으면 로그인 버튼을 무시한다.
    private bool _isLoading;

    private void Start()
    {
        // 처음에는 안내 글을 비우고 로딩 화면을 꺼 둔다.
        _messageText.text = string.Empty;
        _loadingPanel.SetActive(false);

        // 로그인 버튼 클릭을 받는다.
        _loginButton.onClick.AddListener(OnLoginButtonClicked);
    }

    private void OnDestroy()
    {
        // Start에서 등록한 버튼 리스너를 해제한다.
        _loginButton.onClick.RemoveListener(OnLoginButtonClicked);
    }

    private void OnLoginButtonClicked()
    {
        // 이미 GameScene을 불러오는 중이면 두 번 실행하지 않는다.
        if (_isLoading)
        {
            return;
        }

        // 두 칸의 글자를 유스케이스에 넘겨 가입 또는 로그인을 실행한다.
        AuthResult result = _logInOrRegisterUseCase.Execute(_emailInputField.text, _passwordInputField.text);

        // 실패하면 이유를 안내 글에 보여 주고 끝낸다.
        if (!result.IsSuccess)
        {
            _messageText.text = GetFailMessage(result.FailReason);
            return;
        }

        // 성공하면 안내 글과 Console에 로그인한 이메일을 남긴다.
        string message = $"로그인 성공! {AccountManager.Instance.Email}";
        _messageText.text = message;
        Debug.Log(message);

        // 로딩을 시작하고 GameScene을 불러온다.
        _isLoading = true;
        _loginButton.interactable = false;
        StartCoroutine(LoadGameSceneRoutine());
    }

    private IEnumerator LoadGameSceneRoutine()
    {
        // 로그인 화면을 끄고 로딩 화면을 켠 뒤 진행률을 0%로 맞춘다.
        _loginPanel.SetActive(false);
        _loadingPanel.SetActive(true);
        ShowProgress(0f);

        // GameScene을 비동기로 불러오기 시작한다.
        AsyncOperation operation = SceneManager.LoadSceneAsync(GameSceneName);

        // 로딩이 끝날 때까지 매 프레임 진행률을 갱신한다.
        while (!operation.isDone)
        {
            ShowProgress(Mathf.Clamp01(operation.progress / LoadProgressMax));
            yield return null;
        }
    }

    private void ShowProgress(float progress)
    {
        // 슬라이더 값과 「72%」 같은 글자를 함께 갱신한다.
        _progressSlider.value = progress;
        _progressText.text = $"{Mathf.RoundToInt(progress * 100f)}%";
    }

    private static string GetFailMessage(AuthFailReason? failReason)
    {
        // 실패 이유마다 한국어 안내 글을 고른다.
        switch (failReason)
        {
            case AuthFailReason.EmailAlreadyExists:
                return "이미 가입된 이메일입니다.";
            case AuthFailReason.AccountNotFound:
                return "가입되지 않은 계정입니다.";
            case AuthFailReason.WrongPassword:
                return "비밀번호가 맞지 않습니다.";
            default:
                return "로그인에 실패했습니다.";
        }
    }
}
