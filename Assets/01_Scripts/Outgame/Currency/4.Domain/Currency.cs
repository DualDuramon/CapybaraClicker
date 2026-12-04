using System;
using System.Globalization;


// 값 객체 : 값의 성질을 가지면서 객체와 같은 "규칙"을 가진 객체를 의미
// 성질
//  - 객체의 "값"으로 비교한다. (==)
//  - 값이 같으면 같다.(my.천원 과 your.천원은 같은 천원이다!)
//  - 불변 : 수정되는게 아니라 새로 할당되는 것이다.
// 재화 종류와 금액을 한 값으로 묶는 불변 값 객체. 종류와 금액이 모두 같으면 같은 값으로 본다.
public readonly struct Currency : IEquatable<Currency>, IComparable<Currency>
{
    private readonly CurrencyType _type;
    private readonly double _amount;

    public CurrencyType Type => _type;
    public double Amount => _amount;

    // 0인 재화인지 알려준다.
    public bool IsZero => _amount == 0;

    public Currency(CurrencyType type, double amount)
    {
        // 정의되지 않은 값이나 개수용 Length는 재화 종류가 아니므로 막는다.
        if (!Enum.IsDefined(typeof(CurrencyType), type) || type == CurrencyType.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "유효한 재화 종류가 아닙니다.");
        }

        // 음수, NaN, 무한대는 금액으로 쓸 수 없다.
        if (amount < 0 || !double.IsFinite(amount))
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "금액은 0 이상의 유한한 수여야 합니다.");
        }

        // -0.0은 0.0으로 통일해 같음 비교와 해시, 출력이 어긋나지 않게 한다.
        _type = type;
        _amount = amount == 0 ? 0 : amount;
    }

    // 같은 종류끼리 더한다. 합이 표현 범위를 넘으면 생성자에서 예외가 난다.
    public static Currency operator +(Currency left, Currency right)
    {
        EnsureSameType(left, right);
        return new Currency(left._type, left._amount + right._amount);
    }

    // 같은 종류끼리 뺀다. 결과가 음수면 0에서 멈춘다.
    public static Currency operator -(Currency left, Currency right)
    {
        EnsureSameType(left, right);
        return new Currency(left._type, Math.Max(0, left._amount - right._amount));
    }

    // 배율을 곱한다. 음수, NaN, 무한대 배율은 막는다.
    public static Currency operator *(Currency currency, double multiplier)
    {
        if (multiplier < 0 || !double.IsFinite(multiplier))
        {
            throw new ArgumentOutOfRangeException(nameof(multiplier), multiplier, "배율은 0 이상의 유한한 수여야 합니다.");
        }

        return new Currency(currency._type, currency._amount * multiplier);
    }

    // 같은 종류끼리 금액의 크기를 비교한다. 종류가 다르면 CompareTo에서 예외가 난다.
    public static bool operator <(Currency left, Currency right) => left.CompareTo(right) < 0;

    public static bool operator >(Currency left, Currency right) => left.CompareTo(right) > 0;

    public static bool operator <=(Currency left, Currency right) => left.CompareTo(right) <= 0;

    public static bool operator >=(Currency left, Currency right) => left.CompareTo(right) >= 0;

    public bool Equals(Currency other) => _type == other._type && _amount == other._amount;

    // 같은 종류끼리 금액을 비교한다. 종류가 다르면 순서를 정할 수 없어 예외를 던진다.
    public int CompareTo(Currency other)
    {
        EnsureSameType(this, other);
        return _amount.CompareTo(other._amount);
    }

    public override bool Equals(object obj) => obj is Currency other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(_type, _amount);

    // 화면에 적는 유일한 형식. 천 단위 쉼표를 넣고 소수는 버린다. 종류 이름은 붙이지 않는다.
    public string ToFormattedString()
    {
        // 반올림하면 모자란 금액이 충분해 보일 수 있어 내림하고, 문화권과 무관하게 쉼표로 적는다.
        return Math.Floor(_amount).ToString("N0", CultureInfo.InvariantCulture);
    }

    // 두 재화의 종류가 다르면 연산할 수 없다.
    private static void EnsureSameType(Currency left, Currency right)
    {
        if (left._type != right._type)
        {
            throw new InvalidOperationException($"다른 종류의 재화끼리는 연산할 수 없습니다. ({left._type}, {right._type})");
        }
    }
}
