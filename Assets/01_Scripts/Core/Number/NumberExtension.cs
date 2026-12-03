using System;
using System.Globalization;

// 큰 숫자를 1.50K, 2.30M처럼 줄여 적는 확장 메서드를 모아 둔 클래스
public static class NumberExtension
{
    // 1000배마다 붙는 단위. 0번째는 단위 없음
    private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };

    public static string ToFormattedString(this double value)
    {
        // 숫자가 아니거나 무한대면 줄일 수 없으니 그대로 적는다
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        // 부호는 따로 떼어 두고 절댓값으로 계산한다
        bool isNegative = value < 0;
        double scaled = Math.Abs(value);

        // 1000 미만이 될 때까지 1000씩 나누며 단위를 올린다
        int index = 0;
        while (scaled >= 1000 && index < Suffixes.Length - 1)
        {
            scaled /= 1000;
            index++;
        }

        // 1000 미만은 소수 없이, 그 이상은 크기에 맞는 자리수로 반올림한다
        int decimals = index == 0 ? 0 : GetDecimals(scaled);
        double rounded = Math.Round(scaled, decimals, MidpointRounding.AwayFromZero);

        if (rounded >= 1000 && index < Suffixes.Length - 1)
        {
            // 반올림해서 1000이 되면 다음 단위로 올린다
            rounded /= 1000;
            index++;
            decimals = GetDecimals(rounded);
        }
        else if (index > 0)
        {
            // 반올림하다 10이나 100을 넘었으면 자리수를 다시 맞춘다
            decimals = GetDecimals(rounded);
        }

        // 마침표를 소수점으로 고정해 글자로 만들고, 0이 아니면 부호와 단위를 붙인다
        string number = rounded.ToString("F" + decimals, CultureInfo.InvariantCulture);
        string sign = isNegative && rounded > 0 ? "-" : "";
        return sign + number + Suffixes[index];
    }

    // 줄인 값이 100 이상이면 0자리, 10 이상이면 1자리, 그 아래면 2자리
    private static int GetDecimals(double scaled)
    {
        if (scaled >= 100)
        {
            return 0;
        }

        return scaled >= 10 ? 1 : 2;
    }
}
