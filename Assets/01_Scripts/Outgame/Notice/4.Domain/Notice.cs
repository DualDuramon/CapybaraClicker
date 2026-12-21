using System;

// 공지 한 건의 불변 값을 보관한다.
public readonly struct Notice : IEquatable<Notice>
{
    public long Id { get; }
    public string Title { get; }
    public NoticeType Type { get; }
    public string Description { get; }

    public Notice(long id, string title, NoticeType type, string description)
    {
        // 제목, 종류, 본문이 유효한지 확인한다.
        if (title == null)
        {
            throw new ArgumentNullException(nameof(title));
        }
        if (!Enum.IsDefined(typeof(NoticeType), type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }
        if (description == null)
        {
            throw new ArgumentNullException(nameof(description));
        }
        Id = id;
        Title = title;
        Type = type;
        Description = description;
    }

    public bool Equals(Notice other)
    {
        // 식별자, 제목, 종류, 본문이 모두 같으면 같은 공지다.
        return Id == other.Id && Title == other.Title && Type == other.Type && Description == other.Description;
    }

    public override bool Equals(object obj)
    {
        // 공지일 때만 값으로 비교한다.
        return obj is Notice other && Equals(other);
    }

    public override int GetHashCode()
    {
        // 비교에 쓰는 네 값으로 해시를 만든다.
        return HashCode.Combine(Id, Title, Type, Description);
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
