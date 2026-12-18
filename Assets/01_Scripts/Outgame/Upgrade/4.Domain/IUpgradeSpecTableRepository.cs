using Cysharp.Threading.Tasks;

// 업그레이드 기획 테이블을 비동기로 불러와 DTO로 넘긴다. 불러오지 못하면 예외를 던진다.
public interface IUpgradeSpecTableRepository
{
    UniTask<UpgradeSpecTableDTO> LoadAsync();
}
