using Cysharp.Threading.Tasks;

// 처음 쓰는 이메일이면 가입하고, 이미 가입된 이메일이면 로그인하는 시나리오를 맡는 유스케이스 클래스.
public class LogInOrRegisterUseCase
{
    public async UniTask<AuthResult> Execute(string email, string password)
    {
        // 입력한 글자로 계정 값을 만든다.
        Account account = new Account(email, password);

        // 먼저 가입을 시도한다. 처음 쓰는 이메일이면 가입과 함께 로그인 상태가 된다.
        AuthResult result = await AccountManager.Instance.Register(account);

        // 이미 가입된 이메일이면 로그인으로 넘어간다.
        if (result.FailReason == AuthFailReason.EmailAlreadyExists)
        {
            result = await AccountManager.Instance.LogIn(account);
        }

        // 가입이나 로그인의 결과를 그대로 돌려준다.
        return result;
    }
}
