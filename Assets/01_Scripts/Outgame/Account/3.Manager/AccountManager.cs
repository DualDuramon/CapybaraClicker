using Cysharp.Threading.Tasks;

// 인증 서비스로 가입과 로그인을 맡기고, 로그인한 계정의 이메일을 들고 있는 싱글톤 클래스.
public class AccountManager : SingletonBehaviour<AccountManager>
{
    // 가입과 로그인을 맡는 인증 서비스.
    private IAuthService _authService;

    // 로그인한 계정의 이메일. 로그인 전에는 null이다.
    public string Email { get; private set; }
    public string AccessToken { get; private set; }

    public bool IsSignedIn => Email != null;

    protected override void Awake()
    {
        // 싱글톤 등록을 먼저 마친다.
        base.Awake();

        DontDestroyOnLoad(gameObject);

        // 인증 서비스를 만든다.
        //_authService = new LocalAuthService();
        _authService = new ServerAuthService();
    }

    public async UniTask<AuthResult> LogIn(Account account)
    {
        // 인증 서비스에 로그인을 맡긴다.
        AuthResult result = await _authService.LogIn(account);

        // 성공하면 그 계정의 이메일을 들고 있는다.
        if (result.IsSuccess)
        {
            Email = account.Email;
            AccessToken = result.AccessToken;
        }

        // 결과를 그대로 돌려준다.
        return new AuthResult(result.IsSuccess, result.FailReason, accessToken: result.AccessToken);
    }

    public async UniTask<AuthResult> Register(Account account)
    {
        // 인증 서비스에 가입을 맡긴다.
        AuthResult result = await _authService.Register(account);

        // 성공하면 그 계정의 이메일을 들고 있는다.
        if (result.IsSuccess)
        {
            Email = account.Email;
            AccessToken = result.AccessToken;
        }

        // 결과를 그대로 돌려준다.
        return new AuthResult(result.IsSuccess, result.FailReason, accessToken: result.AccessToken);
    }

    public void LogOut()
    {
        // 인증 서비스에 로그아웃을 맡긴다.
        _authService.LogOut();

        // 들고 있던 이메일과 엑세스 토큰을 비운다.
        Email = null;
        AccessToken = null;
    }
}