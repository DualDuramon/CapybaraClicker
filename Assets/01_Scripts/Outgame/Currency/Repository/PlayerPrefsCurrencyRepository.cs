using System.Globalization;
using UnityEngine;

// PlayerPrefs에 재화 잔액을 저장하고 불러오는 저장소.
public class PlayerPrefsCurrencyRepository : ICurrencyRepository
{
    private const string KeyPrefix = "Currency_";

    public void Save(Currency currency)
    {
        // PlayerPrefs는 double을 직접 저장하지 못해 정밀도를 잃지 않는 문자열("R")로 바꾼다.
        // 문화권에 따라 소수점 표기가 달라지지 않도록 InvariantCulture를 쓴다.
        string value = currency.Amount.ToString("R", CultureInfo.InvariantCulture);

        // 재화 종류별 키에 저장한다. 디스크에는 Unity가 종료·일시정지할 때 기록한다.
        PlayerPrefs.SetString(GetKey(currency.Type), value);
    }

    public Currency Load(CurrencyType type)
    {
        // 저장된 값이 없으면 처음 시작하는 것이므로 0인 재화를 돌려준다.
        string key = GetKey(type);
        if (!PlayerPrefs.HasKey(key))
        {
            return new Currency(type, 0);
        }

        // 문자열을 double로 되돌린다. 깨졌거나 유한하지 않거나 음수면 Currency를 만들 수 없으므로 0으로 취급한다.
        string value = PlayerPrefs.GetString(key);
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double amount)
            || !double.IsFinite(amount)
            || amount < 0)
        {
            Debug.LogWarning($"저장된 재화 값이 잘못돼 0으로 불러온다. type : {type}, value : {value}");
            return new Currency(type, 0);
        }

        // 검증을 마친 금액으로 재화를 만든다.
        return new Currency(type, amount);
    }

    private static string GetKey(CurrencyType type)
    {
        return KeyPrefix + type;
    }
}
