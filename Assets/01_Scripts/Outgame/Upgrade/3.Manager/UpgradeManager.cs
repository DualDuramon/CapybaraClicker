using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 업그레이드 다섯 종류의 현재 상태(레벨)를 들고 있는 매니저. 기획 값은 테이블에서 읽고 레벨은 저장소로 저장하며, 재화는 다루지 않는다. 클릭·자동 파워도 여기서 계산한다.
public class UpgradeManager : SingletonBehaviour<UpgradeManager>
{
    private const string LoginSceneName = "LoginScene";

    [SerializeField] private UpgradeSpecTableSO _specTable;

    // 종류별 업그레이드. Awake에서 테이블의 줄마다 저장된 레벨로 만든다.
    private readonly Dictionary<UpgradeType, Upgrade> _upgrades = new Dictionary<UpgradeType, Upgrade>();

    private IUpgradeRepository _repository;

    // 업그레이드 레벨이 오르면 알린다. UI는 이 이벤트를 구독하고, 매니저는 UI를 모른다.
    public event Action<IReadOnlyUpgrade> OnUpgradeChanged;

    // 클릭 한 번의 파워. 저장해 두지 않고 읽을 때마다 현재 레벨의 효과로 계산한다.
    public double ClickPower =>
        (1 + Get(UpgradeType.ClickFlat).Effect)
        * (1 + Get(UpgradeType.ClickPercent).Effect / 100)
        * (1 + Get(UpgradeType.AllPercent).Effect / 100);

    // 오리 자동 공격 한 번의 파워. 저장해 두지 않고 읽을 때마다 현재 레벨의 효과로 계산한다.
    public double AutoPower =>
        (1 + Get(UpgradeType.AutoFlat).Effect)
        * (1 + Get(UpgradeType.AutoPercent).Effect / 100)
        * (1 + Get(UpgradeType.AllPercent).Effect / 100);

    protected override void Awake()
    {
        base.Awake();

        // 중복 인스턴스라 파괴되는 중이면 만들지 않는다.
        if (Instance != this)
        {
            return;
        }

        // 테이블이 연결되지 않았으면 만들 수 없다.
        if (_specTable == null)
        {
            throw new InvalidOperationException("UpgradeManager에 UpgradeSpecTableSO가 연결되지 않았습니다.");
        }

        // 로그인한 이메일이 없으면(로그인 없이 GameScene을 바로 연 경우) 계정별 저장 키를 만들 수 없다. 경고를 남기고 LoginScene을 연다.
        if (AccountManager.Instance == null || !AccountManager.Instance.IsSignedIn)
        {
            Debug.LogWarning("로그인한 이메일이 없어 업그레이드를 불러오지 못한다. LoginScene을 연다.");
            SceneManager.LoadScene(LoginSceneName);
            return;
        }

        // 로그인한 이메일로 저장소를 정한다. UI의 Start보다 먼저라 첫 Refresh에 저장된 레벨이 반영된다.
        //_repository = new PlayerPrefsUpgradeRepository(AccountManager.Instance.Email);
        _repository = PlayerDataManager.Instance.UpgradeRepository;

        // 테이블의 줄마다 저장된 레벨의 Upgrade를 불러오고, 이미 있는 종류는 겹친 것으로 모아 둔다.
        List<UpgradeType> duplicated = new List<UpgradeType>();
        foreach (UpgradeSpec spec in _specTable.Specs)
        {
            // 정의되지 않은 값이나 개수용 Length는 업그레이드 종류가 아니다.
            if (spec.Type < 0 || spec.Type >= UpgradeType.Length)
            {
                throw new InvalidOperationException($"UpgradeSpecTable에 유효하지 않은 업그레이드 종류가 있습니다: {spec.Type}");
            }

            if (!_upgrades.TryAdd(spec.Type, _repository.Load(spec)))
            {
                duplicated.Add(spec.Type);
            }
        }

        // 다섯 종류 중 테이블에 없는 것을 모은다. 개수용 Length는 종류가 아니므로 제외한다.
        List<UpgradeType> missing = new List<UpgradeType>();
        for (UpgradeType type = 0; type < UpgradeType.Length; type++)
        {
            if (!_upgrades.ContainsKey(type))
            {
                missing.Add(type);
            }
        }

        // 빠졌거나 겹친 종류가 있으면 무엇인지 적어 예외를 던진다.
        if (missing.Count > 0 || duplicated.Count > 0)
        {
            throw new InvalidOperationException(
                $"UpgradeSpecTable에는 업그레이드 종류가 한 번씩 있어야 합니다. 빠진 종류: [{string.Join(", ", missing)}], 겹친 종류: [{string.Join(", ", duplicated)}]");
        }
    }

    // 종류로 읽기 전용 업그레이드를 돌려준다. 레벨은 TryLevelUp으로만 올릴 수 있다.
    public IReadOnlyUpgrade Get(UpgradeType type) => _upgrades[type];

    // 그 종류의 레벨을 하나 올린다. 최대 레벨이면 false를 돌려주고 알리지 않는다.
    public bool TryLevelUp(UpgradeType type)
    {
        // 레벨을 올리지 못하면 바뀐 게 없으므로 저장하지도 알리지도 않는다.
        Upgrade upgrade = _upgrades[type];
        if (!upgrade.TryLevelUp())
        {
            return false;
        }

        // 오른 레벨을 저장소에 기록한다.
        _repository.Save(upgrade);

        // 바뀐 것을 UI에 알린다.
        OnUpgradeChanged?.Invoke(upgrade);
        return true;
    }
}
