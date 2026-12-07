//계정 가입과 로그인, 로그아웃을 맡는 인증 서비스의 약속
public interface IAuthService
{
    //로그인
    AuthResult LogIn(Account account);

    //회원가입
    AuthResult Register(Account account);

    //로그아웃
    void LogOut();
}
