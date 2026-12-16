using System;

// 가입이나 로그인에 쓰는 이메일과 비밀번호를 한 값으로 묶은, 만든 뒤에는 바뀌지 않는 객체. 이메일·비밀번호 규칙은 각각의 명세가 판단한다.
// 가입 : 이미 있는 이메일이면 실패(EmailAlreadyExists). 아니면 이메일과 비밀번호를 저장하고 성공
// 로그인: 없는 이메일이면 실패(AccountNotFound), 비밀번호가 틀리면 실패(WrongPassward)
// DDD 기반 엔티티
public sealed class Account
{
    private static readonly EmailSpecification EmailRule = new EmailSpecification();
    private static readonly PasswordSpecification PasswordRule = new PasswordSpecification();

    public string Email { get; }

    public string Password { get; }

    public Account(string email, string password)
    {
        // 이메일과 비밀번호가 비어 있으면 만들 수 없다.
        if (email == null)
        {
            throw new ArgumentNullException(nameof(email), "이메일이 비어 있습니다.");
        }

        if (password == null)
        {
            throw new ArgumentNullException(nameof(password), "비밀번호가 비어 있습니다.");
        }

        // 앞뒤 공백을 지우고 소문자로 맞춘다.
        string normalizedEmail = email.Trim().ToLowerInvariant();

        // 이메일 규칙을 지키지 않으면 명세의 안내문으로 막는다.
        if (!EmailRule.IsSatisfiedBy(normalizedEmail))
        {
            throw new ArgumentException(EmailRule.ErrorMessage, nameof(email));
        }

        // 비밀번호 규칙을 지키지 않으면 명세의 안내문으로 막는다.
        if (!PasswordRule.IsSatisfiedBy(password))
        {
            throw new ArgumentException(PasswordRule.ErrorMessage, nameof(password));
        }

        Email = normalizedEmail;
        Password = password;
    }
}
