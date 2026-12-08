using System;
using System.Globalization;
using UnityEngine;

// PlayerPrefs에 출석 기록(받은 칸 수, 마지막 수령 날짜)을 저장하고 불러오는 저장소. 모든 키 앞에 이메일을 붙여 계정마다 따로 저장한다.
// 다른 저장소와 달리 Save 안에서 PlayerPrefs.Save()를 바로 불러 디스크에 기록한다. 수령 직후 앱이 강제로 꺼져도 같은 칸을 다시 받지 못하게 하기 위해서다(ADR-4).
public class PlayerPrefsAttendanceRepository : IAttendanceRepository
{
    private const string KeyPrefix = "Attendance_";            // {이메일}_Attendance_ClaimedCount, {이메일}_Attendance_LastClaimDate
    private const string CountKeyName = "ClaimedCount";        // 받은 칸 수 키의 이름
    private const string DateKeyName = "LastClaimDate";        // 마지막 수령 날짜 키의 이름
    private const string DateFormat = "yyyy-MM-dd";            // CultureInfo.InvariantCulture로 쓰고 읽는다.
    private const int DayCount = 7;                            // 한 바퀴의 칸 수. 받은 칸 수의 위 끝이다.

    private readonly string _email;

    // 이메일이 null, 빈 문자열, 공백뿐이면 계정을 구분할 수 없으므로 만들지 않는다.
    public PlayerPrefsAttendanceRepository(string email)
    {
        // 이메일이 비어 있으면 계정을 구분할 수 없으므로 만들지 않는다.
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("이메일이 비어 있습니다.", nameof(email));
        }

        _email = email;
    }

    // 받은 칸 수와 마지막 수령 날짜를 쓰고 PlayerPrefs.Save()를 부른다. 날짜가 없으면(0칸) 날짜 키를 지운다.
    public void Save(Attendance attendance)
    {
        // 받은 칸 수를 칸 수 키에 쓴다.
        PlayerPrefs.SetInt(GetKey(CountKeyName), attendance.ClaimedCount);

        // 마지막 수령 날짜는 문화권과 무관한 yyyy-MM-dd 문자열로 쓰고, 날짜가 없으면 이전 키가 남지 않게 지운다.
        if (attendance.LastClaimDate.HasValue)
        {
            PlayerPrefs.SetString(GetKey(DateKeyName), attendance.LastClaimDate.Value.ToString(DateFormat, CultureInfo.InvariantCulture));
        }
        else
        {
            PlayerPrefs.DeleteKey(GetKey(DateKeyName));
        }

        // 수령 직후 앱이 꺼져도 남도록 바로 디스크에 기록한다(ADR-4).
        PlayerPrefs.Save();
    }

    // 저장된 기록으로 Attendance를 만든다. 키가 없으면 0칸, 날짜 없음. 값이 깨졌으면 경고를 남기고 0칸, 날짜 없음.
    public Attendance Load()
    {
        // 두 키가 모두 없으면 처음 시작하는 것이므로 0칸, 날짜 없음이다.
        string countKey = GetKey(CountKeyName);
        string dateKey = GetKey(DateKeyName);
        bool hasDate = PlayerPrefs.HasKey(dateKey);
        if (!PlayerPrefs.HasKey(countKey) && !hasDate)
        {
            return new Attendance(0, null);
        }

        // 칸 수는 0~7 안이어야 하고, 아니면 깨진 값이다.
        int count = PlayerPrefs.GetInt(countKey, 0);
        bool isBroken = count < 0 || count > DayCount;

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

        // 칸 수와 날짜 유무가 앞뒤가 맞지 않아도(0칸인데 날짜 있음, 1칸 이상인데 날짜 없음) 깨진 값이다.
        if ((count == 0) == date.HasValue)
        {
            isBroken = true;
        }

        // 깨졌으면 경고를 한 번 남기고 0칸, 날짜 없음으로 돌려준다.
        if (isBroken)
        {
            Debug.LogWarning($"저장된 출석 기록이 깨져 0칸으로 불러온다. email : {_email}, count : {count}, date : {(hasDate ? PlayerPrefs.GetString(dateKey) : "없음")}");
            return new Attendance(0, null);
        }

        // 읽은 값으로 출석을 만든다.
        return new Attendance(count, date);
    }

    private string GetKey(string name)
    {
        // 이메일을 맨 앞에 붙여 {이메일}_Attendance_ClaimedCount 꼴의 키를 만든다.
        return $"{_email}_{KeyPrefix}{name}";
    }
}
