using System;
using System.Globalization;
using UnityEngine;

// PlayerPrefs에 룰렛 사용 기록(쓴 횟수, 마지막으로 돌린 날짜)을 저장하고 불러오는 저장소. 모든 키 앞에 이메일을 붙여 계정마다 따로 저장한다.
// Save 안에서 PlayerPrefs.Save()를 바로 불러 디스크에 기록한다. 누른 직후 앱이 강제로 꺼져도 같은 회전을 다시 받지 못하게 하기 위해서다(ADR).
public class PlayerPrefsRouletteRepository : IRouletteRepository
{
    private const string KeyPrefix = "Roulette_";          // {이메일}_Roulette_UsedCount, {이메일}_Roulette_LastSpinDate
    private const string CountKeyName = "UsedCount";       // 쓴 횟수 키의 이름
    private const string DateKeyName = "LastSpinDate";     // 마지막으로 돌린 날짜 키의 이름
    private const string DateFormat = "yyyy-MM-dd";        // CultureInfo.InvariantCulture로 쓰고 읽는다.

    private readonly string _email;

    // 이메일이 null, 빈 문자열, 공백뿐이면 계정을 구분할 수 없으므로 만들지 않는다.
    public PlayerPrefsRouletteRepository(string email)
    {
        // 이메일이 비어 있으면 계정을 구분할 수 없으므로 만들지 않는다.
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("이메일이 비어 있습니다.", nameof(email));
        }

        _email = email;
    }

    // 쓴 횟수와 마지막 날짜를 쓰고 PlayerPrefs.Save()를 부른다. 날짜가 없으면(0회) 날짜 키를 지운다.
    public void Save(RouletteSpins spins)
    {
        // 쓴 횟수를 횟수 키에 쓴다.
        PlayerPrefs.SetInt(GetKey(CountKeyName), spins.UsedCount);

        // 날짜는 문화권과 무관한 yyyy-MM-dd 문자열로 쓰고, 날짜가 없으면 이전 키가 남지 않게 지운다.
        if (spins.LastSpinDate.HasValue)
        {
            PlayerPrefs.SetString(GetKey(DateKeyName), spins.LastSpinDate.Value.ToString(DateFormat, CultureInfo.InvariantCulture));
        }
        else
        {
            PlayerPrefs.DeleteKey(GetKey(DateKeyName));
        }

        // 누른 직후 앱이 꺼져도 남도록 바로 디스크에 기록한다.
        PlayerPrefs.Save();
    }

    // 저장된 기록으로 RouletteSpins를 만든다. 키가 없으면 0회, 날짜 없음. 값이 깨졌으면 경고를 남기고 0회, 날짜 없음.
    public RouletteSpins Load()
    {
        // 두 키가 모두 없으면 처음 시작하는 것이므로 0회, 날짜 없음이다.
        string countKey = GetKey(CountKeyName);
        string dateKey = GetKey(DateKeyName);
        bool hasDate = PlayerPrefs.HasKey(dateKey);
        if (!PlayerPrefs.HasKey(countKey) && !hasDate)
        {
            return new RouletteSpins(0, null);
        }

        // 횟수는 0~3 안이어야 하고, 아니면 깨진 값이다.
        int count = PlayerPrefs.GetInt(countKey, 0);
        bool isBroken = count < 0 || count > RouletteSpins.DailySpinCount;

        // 날짜 키가 있으면 yyyy-MM-dd로 읽고, 읽을 수 없으면 깨진 값이다.
        DateTime? date = null;
        if (hasDate)
        {
            if (DateTime.TryParseExact(PlayerPrefs.GetString(dateKey), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
            {
                date = parsed;
            }
            else
            {
                isBroken = true;
            }
        }

        // 횟수와 날짜 유무가 앞뒤가 맞지 않아도(0회인데 날짜 있음, 1회 이상인데 날짜 없음) 깨진 값이다.
        if ((count == 0) == date.HasValue)
        {
            isBroken = true;
        }

        // 깨졌으면 경고를 한 번 남기고 0회, 날짜 없음으로 돌려준다.
        if (isBroken)
        {
            Debug.LogWarning($"저장된 룰렛 기록이 깨져 0회로 불러온다. email : {_email}, count : {count}, date : {(hasDate ? PlayerPrefs.GetString(dateKey) : "없음")}");
            return new RouletteSpins(0, null);
        }

        // 읽은 값으로 기록을 만든다.
        return new RouletteSpins(count, date);
    }

    private string GetKey(string name)
    {
        // 이메일을 맨 앞에 붙여 {이메일}_Roulette_UsedCount 꼴의 키를 만든다.
        return $"{_email}_{KeyPrefix}{name}";
    }
}
