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

        return new AuthResult(true, null);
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

        return new AuthResult(true, null);
    }

    public void LogOut()
    {
        return;
    }

}
