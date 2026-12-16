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
    [SerializeField] private GameObject _popupBanner;
    [SerializeField] private Slider _progressSlider;
    [SerializeField] private TextMeshProUGUI _progressText;

    // 가입과 로그인을 한 번에 처리하는 유스케이스.
    private readonly LogInOrRegisterUseCase _logInOrRegisterUseCase = new LogInOrRegisterUseCase();

    // 이메일과 비밀번호가 규칙을 지키는지 답하는 명세.
    private readonly EmailSpecification _emailSpecification = new EmailSpecification();
    private readonly PasswordSpecification _passwordSpecification = new PasswordSpecification();

    // GameScene을 불러오는 중인지. 켜져 있으면 로그인 버튼을 무시한다.
    private bool _isLoading;
    private bool _isLogining = false;

    private void Start()
    {
        // 처음에는 안내 글을 비우고 로딩 화면을 꺼 둔다.
        _messageText.text = string.Empty;
        _loadingPanel.SetActive(false);

        // 입력이 규칙을 지킬 때만 로그인 버튼을 켠다. 입력 전에는 안내 글 없이 버튼만 꺼 둔다.
        _loginButton.interactable = GetInputError() == null;

        // 입력이 바뀔 때마다 검사하도록 입력칸 두 개를 구독한다.
        _emailInputField.onValueChanged.AddListener(OnInputChanged);
        _passwordInputField.onValueChanged.AddListener(OnInputChanged);

        // 로그인 버튼 클릭을 받는다.
        _loginButton.onClick.AddListener(OnLoginButtonClicked);
    }

    private void OnDestroy()
    {
        // Start에서 등록한 리스너를 해제한다.
        _emailInputField.onValueChanged.RemoveListener(OnInputChanged);
        _passwordInputField.onValueChanged.RemoveListener(OnInputChanged);
        _loginButton.onClick.RemoveListener(OnLoginButtonClicked);
    }

    private void OnInputChanged(string _)
    {
        // 불러오는 중에는 로그인 버튼을 다시 켜지 않는다.
        if (_isLoading)
        {
            return;
        }

        // 규칙을 어긴 이유를 안내 글에 보여 주고, 지켰으면 글을 비운 뒤 버튼을 켠다.
        string error = GetInputError();
        _messageText.text = error ?? string.Empty;
        _loginButton.interactable = error == null;
    }

    private string GetInputError()
    {
        // 이메일, 비밀번호 순으로 검사해 처음 어긴 규칙의 안내문을 돌려주고, 모두 지켰으면 null을 돌려준다.
        if (!_emailSpecification.IsSatisfiedBy(_emailInputField.text))
        {
            return _emailSpecification.ErrorMessage;
        }

        if (!_passwordSpecification.IsSatisfiedBy(_passwordInputField.text))
        {
            return _passwordSpecification.ErrorMessage;
        }

        return null;
    }

    private async void OnLoginButtonClicked()
    {
        // 이미 GameScene을 불러오는 중이면 두 번 실행하지 않는다.
        if (_isLoading || _isLogining)
        {
            return;
        }
        _isLogining = true;
        // 두 칸의 글자를 유스케이스에 넘겨 가입 또는 로그인을 실행한다.

        AuthResult result = await _logInOrRegisterUseCase.Execute(_emailInputField.text, _passwordInputField.text);

        _isLogining = false;
        // 실패하면 이유를 안내 글에 보여 주고 끝낸다.
        if (!result.IsSuccess)
        {
            _messageText.text = GetFailMessage(result.FailReason);
            return;
        }

        // 성공하면 안내 글과 Console에 로그인한 이메일을 남긴다.
        string message = $"서버 유저 데이터 불러오는 중...";
        _messageText.text = message;

        _isLoading = true;
        _loginButton.interactable = false;

        try
        {
            await PlayerDataManager.Instance.LoadAsync();
            StartCoroutine(LoadGameSceneRoutine());
        }
        catch
        {
            _messageText.text = $"서버 유저 데이터 불러오기 실패";
            _popupBanner.SetActive(true);
            _isLoading = false;
            _loginButton.interactable = true;
        }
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
