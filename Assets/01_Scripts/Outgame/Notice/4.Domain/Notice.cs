using System;

// 공지 한 건의 불변 값을 보관한다.
public readonly struct Notice : IEquatable<Notice>
{
    public long Id { get; }
    public string Title { get; }
    public NoticeType Type { get; }

    public Notice(long id, string title, NoticeType type)
    {
        // 제목과 종류가 유효한지 확인한다.
        if (title == null)
        {
            throw new ArgumentNullException(nameof(title));
        }
        if (!Enum.IsDefined(typeof(NoticeType), type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }
        Id = id;
        Title = title;
        Type = type;
    }

    public bool Equals(Notice other)
    {
        // 식별자, 제목, 종류가 모두 같으면 같은 공지다.
        return Id == other.Id && Title == other.Title && Type == other.Type;
    }

    public override bool Equals(object obj)
    {
        // 공지일 때만 값으로 비교한다.
        return obj is Notice other && Equals(other);
    }

    public override int GetHashCode()
    {
        // 비교에 쓰는 세 값으로 해시를 만든다.
        return HashCode.Combine(Id, Title, Type);
    }

    public static bool operator ==(Notice left, Notice right)
    {
        // 값 비교에 맡긴다.
        return left.Equals(right);
    }

    public static bool operator !=(Notice left, Notice right)
    {
        // 값 비교의 반대를 돌려준다.
        return !left.Equals(right);
    }
}
