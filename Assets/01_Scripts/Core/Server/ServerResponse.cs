//게임 API 서버가 돌려주는 상태 코드와 본문(데이터)를 담는 클래스
public class ServerResponse
{
    public long StatusCode { get; }
    public string Body { get; }

    public bool IsSuccess => 200 <= StatusCode && StatusCode < 300; //200번대면 성공, 400번대면 요청에대한 실패, 500번대면 서버에 대한 문제

    public ServerResponse(long statusCode, string body)
    {
        StatusCode = statusCode;
        Body = body;
    }
}
