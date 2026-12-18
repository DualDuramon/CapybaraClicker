using Cysharp.Threading.Tasks;

// 출석 보상 테이블을 비동기로 불러와 DTO로 넘긴다. 불러오지 못하면 예외를 던진다.
public interface IAttendanceRewardTableRepository
{
    UniTask<AttendanceRewardTableDTO> LoadAsync();
}
