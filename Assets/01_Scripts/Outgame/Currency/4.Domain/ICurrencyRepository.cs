// 재화를 저장하고 불러오는 약속. 저장 방식(PlayerPrefs, 서버 등)은 구현체가 정한다.
public interface ICurrencyRepository
{
    void Save(Currency currency);
    Currency Load(CurrencyType type);
}
