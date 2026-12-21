using Cysharp.Threading.Tasks;
using Supabase;
using Supabase.Postgrest.Models;
using System.Collections.Generic;
using System.Threading;

// Supabase 테이블을 읽는 공용 API.
public static class SupabaseApi
{
    //supabase 프로젝트의 주소와 공개 키
    // TODO : 아래 내용을 .env 파일에서 읽어오게 하기
    private const string SUPABASE_URL = "https://dynbxhxakscajqstqcdf.supabase.co";
    private const string SUPABASE_PUBLISHABLE_KEY = "sb_publishable_ENCPj3bulsirwZagGEg4Hw_mChg-NPt";

    public static async UniTask<List<T>> GetAllAsync<T>(CancellationToken cancellationToken = default) where T : BaseModel, new()
    {
        //1. supabase 연결
        var supabase = new Client(SUPABASE_URL, SUPABASE_PUBLISHABLE_KEY);

        //2. 데이터베이스로부터 T 타입 데이터 행들 읽어오기
        var datas = await supabase.From<T>().Get(cancellationToken);

        return datas.Models; //리스트로 변환
    }
}