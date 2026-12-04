// 업그레이드를 저장하고 불러오는 약속. 저장 방식(PlayerPrefs, 서버 등)은 구현체가 정한다.
public interface IUpgradeRepository
{
    void Save(Upgrade upgrade);
    Upgrade Load(UpgradeSpec spec);
}
