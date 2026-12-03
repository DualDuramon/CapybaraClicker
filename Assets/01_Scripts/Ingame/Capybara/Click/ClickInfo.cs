using UnityEngine;

public enum ClickType
{
    Manual,
    Auto
}

//읽기 전용 클릭정보 구조체
public readonly struct ClickInfo
{
    public double Damage { get; }
    public Vector2 HitPosition { get; }
    public ClickType ClickType { get; }

    public ClickInfo(double damage, Vector2 hitPosition, ClickType clickType)
    {
        Damage = damage;
        HitPosition = hitPosition;
        ClickType = clickType;
    }
}