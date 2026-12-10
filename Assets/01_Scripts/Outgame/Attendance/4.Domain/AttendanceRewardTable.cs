using System;
using System.Globalization;
using System.IO;
using CsvHelper;
using CsvHelper.Configuration;

// 서버 CSV에서 읽은 1~7일차 보상을 메모리에 보관한다.
public sealed class AttendanceRewardTable
{
    private const int DayCount = 7;

    private readonly Currency[] _rewards;

    private AttendanceRewardTable(Currency[] rewards)
    {
        _rewards = rewards;
    }

    // day,type,amount 형식의 모든 행을 검증한 뒤 테이블을 만든다.
    public static AttendanceRewardTable Parse(string csv)
    {
        // CsvHelper로 BOM을 제외한 내용을 읽고 잘못된 따옴표는 파싱 오류로 처리한다.
        using var reader = new StringReader(csv?.TrimStart('\uFEFF') ?? string.Empty);
        var configuration = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            TrimOptions = TrimOptions.Trim,
            LineBreakInQuotedFieldIsBadData = true,
            BadDataFound = args => throw new FormatException($"CSV {args.Context.Parser.RawRow}행의 따옴표 형식이 잘못됐습니다.")
        };
        using var parser = new CsvParser(reader, configuration);
        string[] columns = parser.Read() ? parser.Record : Array.Empty<string>();
        if (columns.Length != 3 || columns[0] != "day" || columns[1] != "type" || columns[2] != "amount")
        {
            throw new FormatException("CSV 헤더는 day,type,amount여야 합니다.");
        }

        // 행 순서와 관계없이 일차에 맞는 위치에 저장한다.
        var rewards = new Currency[DayCount];
        int rewardCount = 0;
        while (parser.Read())
        {
            int lineNumber = parser.RawRow;
            if (parser.Count == 1 && string.IsNullOrWhiteSpace(parser.RawRecord))
            {
                continue;
            }

            string[] fields = parser.Record;
            if (fields.Length != 3 ||
                !int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out int day) ||
                day < 1 || day > DayCount || !rewards[day - 1].IsZero)
            {
                throw new FormatException($"CSV {lineNumber}행의 열 개수나 일차가 잘못됐거나 일차가 중복됐습니다.");
            }

            // 골드와 젬의 이름만 허용하고 금액은 서버의 소수점 표기로 읽는다.
            if (!Enum.TryParse(fields[1], true, out CurrencyType type) ||
                (type != CurrencyType.Gold && type != CurrencyType.Gem) ||
                !string.Equals(fields[1], type.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatException($"CSV {lineNumber}행의 재화 종류는 Gold 또는 Gem이어야 합니다.");
            }

            if (!double.TryParse(fields[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double amount) ||
                amount <= 0 || !double.IsFinite(amount))
            {
                throw new FormatException($"CSV {lineNumber}행의 보상은 0보다 큰 유한한 수여야 합니다.");
            }

            rewards[day - 1] = new Currency(type, amount);
            rewardCount++;
        }

        // 7일치가 모두 있어야 게임에서 쓸 수 있다.
        if (rewardCount != DayCount)
        {
            throw new FormatException($"CSV에 {DayCount}일치 출석 보상이 필요합니다. 현재 {rewardCount}일치입니다.");
        }

        return new AttendanceRewardTable(rewards);
    }

    // n일차(1~7)의 보상을 재화 값으로 돌려준다.
    public Currency GetReward(int day)
    {
        // 1부터 세는 일차를 0부터 세는 배열 위치로 바꾼다.
        if (day < 1 || day > DayCount)
        {
            throw new ArgumentOutOfRangeException(nameof(day), day, $"일차는 1부터 {DayCount}까지여야 합니다.");
        }

        return _rewards[day - 1];
    }
}
