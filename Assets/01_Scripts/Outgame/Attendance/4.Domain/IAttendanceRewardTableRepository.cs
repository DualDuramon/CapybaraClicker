using System;
using System.Collections;

// 출석 보상 CSV를 불러와 원본 또는 다운로드 실패 사유를 넘긴다.
public interface IAttendanceRewardTableRepository
{
    IEnumerator Load(Action<string> onSuccess, Action<string> onFailure);
}
