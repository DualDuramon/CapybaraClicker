using Cysharp.Threading.Tasks;
using System;
using UnityEngine;

public class ServerAuthService : IAuthService
{
    public async UniTask<AuthResult> LogIn(Account account)
    {
        if (account == null)
        {
            throw new ArgumentNullException(nameof(account));
        }

        AccountRequest accountRequest = new AccountRequest(account.Email, account.Password);
        string json = JsonUtility.ToJson(accountRequest);

        ServerResponse response = await ServerAPI.PostAsync("/auth/login", json);

        if (response.StatusCode == 401)
        {
            return new AuthResult(false, AuthFailReason.AccountNotFound);
        }

        if (!response.IsSuccess)
        {
            Debug.LogWarning($"{nameof(ServerAuthService)} : {response.StatusCode}, {response.Body}");
            return new AuthResult(false, null);
        }

        LoginResponse loginResponse = JsonUtility.FromJson<LoginResponse>(response.Body);

        return new AuthResult(true, null, accessToken: loginResponse.access_token);
    }

    public async UniTask<AuthResult> Register(Account account)
    {
        if (account == null)
        {
            throw new ArgumentNullException(nameof(account));
        }

        AccountRequest accountRequest = new AccountRequest(account.Email, account.Password);
        string json = JsonUtility.ToJson(accountRequest);

        ServerResponse response = await ServerAPI.PostAsync("/auth/register", json);

        if (response.StatusCode == 400)
        {
            return new AuthResult(false, AuthFailReason.EmailAlreadyExists);
        }

        if (!response.IsSuccess)
        {
            Debug.LogWarning($"{nameof(ServerAuthService)} : {response.StatusCode}, {response.Body}");
            return new AuthResult(false, null);
        }

        // 가입에 성공하면 서버가 같이 발급한 토큰을 읽어 돌려준다.
        LoginResponse registerResponse = JsonUtility.FromJson<LoginResponse>(response.Body);

        return new AuthResult(true, null, accessToken: registerResponse.access_token);
    }

    public void LogOut()
    {
        return;
    }

}
