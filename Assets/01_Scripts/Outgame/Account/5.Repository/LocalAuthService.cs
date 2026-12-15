using Cysharp.Threading.Tasks;
using System;
using UnityEngine;


// 계정을 이 기기의 PlayerPrefs에 이메일마다 저장하고, 그것으로 가입과 로그인을 처리하는 일반 클래스.
public class LocalAuthService : IAuthService
{
    private const string KeyPrefix = "Auth_";

    public UniTask<AuthResult> Register(Account account)
    {
        // 계정이 비어 있으면 처리할 수 없다.
        if (account == null)
        {
            throw new ArgumentNullException(nameof(account));
        }

        // 이메일의 키를 만든다.
        string key = GetKey(account.Email);

        // 이미 저장된 이메일이면 실패한다.
        if (PlayerPrefs.HasKey(key))
        {
            return UniTask.FromResult(new AuthResult(false, AuthFailReason.EmailAlreadyExists));
        }

        // 이메일의 키에 비밀번호를 저장한다.
        PlayerPrefs.SetString(key, account.Password);

        // 디스크에 바로 기록한다.
        PlayerPrefs.Save();

        // 가입 성공을 알린다.
        return UniTask.FromResult(new AuthResult(true, null));
    }

    public UniTask<AuthResult> LogIn(Account account)
    {
        // 계정이 비어 있으면 처리할 수 없다.
        if (account == null)
        {
            throw new ArgumentNullException(nameof(account));
        }

        // 이메일의 키를 만든다.
        string key = GetKey(account.Email);

        // 저장된 이메일이 없으면 실패한다.
        if (!PlayerPrefs.HasKey(key))
        {
            return UniTask.FromResult(new AuthResult(false, AuthFailReason.AccountNotFound));
        }

        // 저장된 비밀번호와 다르면 실패한다.
        string savedPassword = PlayerPrefs.GetString(key, string.Empty);
        if (savedPassword != account.Password)
        {
            return UniTask.FromResult(new AuthResult(false, AuthFailReason.WrongPassword));
        }

        // 로그인 성공을 알린다.
        return UniTask.FromResult(new AuthResult(true, null));
    }

    public void LogOut()
    {
        // 이 기기에는 로그인 상태를 따로 저장하지 않으므로 지울 것이 없다.
    }

    // 이메일마다 다른 PlayerPrefs 키를 만드는 유일한 곳.
    private static string GetKey(string email)
    {
        return KeyPrefix + email;
    }
}