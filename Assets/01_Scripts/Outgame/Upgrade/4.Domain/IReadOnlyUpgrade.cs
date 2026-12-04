// 업그레이드를 읽기만 하는 약속. UI와 유스케이스는 이 약속으로만 업그레이드를 받아 레벨을 직접 바꾸지 못한다. 레벨은 UpgradeManager.TryLevelUp으로만 올린다.
public interface IReadOnlyUpgrade
{
    UpgradeSpec Spec { get; }
    UpgradeType Type { get; }
    int Level { get; }

    // 최대 레벨에 도달했는지 알려 준다.
    bool IsMaxLevel { get; }

    // 지금 레벨의 비용.
    Currency Cost { get; }

    // 지금 레벨의 효과.
    double Effect { get; }
}
