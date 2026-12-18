using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 업그레이드 다섯 종류의 현재 상태(레벨)를 들고 있는 매니저. 기획 값은 테이블에서 읽고 레벨은 저장소로 저장하며, 재화는 다루지 않는다. 클릭·자동 파워도 여기서 계산한다.
public class UpgradeManager : SingletonBehaviour<UpgradeManager>
{
    private const string LoginSceneName = "LoginScene";

    // 로그인 때 서버 테이블을 받지 못했거나 서버 테이블이 올바르지 않을 때 대신 쓰는 기획 테이블.
    [SerializeField] private UpgradeSpecTableSO _specTable;

    // 종류별 업그레이드. Awake에서 서버 테이블(없으면 SO)의 줄마다 저장된 레벨로 만든다.
    private Dictionary<UpgradeType, Upgrade> _upgrades = new Dictionary<UpgradeType, Upgrade>();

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

        // 로그인 화면에서 받아 둔 서버 테이블로 업그레이드를 만든다. 없거나 올바르지 않으면 SO로 만든다.
        if (!TryBuildFromServerTable(PlayerDataManager.Instance.UpgradeSpecTable))
        {
            _upgrades = BuildUpgrades(_specTable.Specs, "SO");
        }
    }

    // 서버 테이블(DTO)을 기획 값으로 바꾸고 저장된 레벨로 업그레이드를 만든다. 성공하면 true를 돌려준다.
    private bool TryBuildFromServerTable(UpgradeSpecTableDTO dto)
    {
        // 로그인 때 받지 못했으면 쓸 서버 테이블이 없다.
        if (dto == null)
        {
            return false;
        }

        // 줄마다 기획 값으로 바꿔 업그레이드를 만든다. 종류·값 검증 실패나 저장된 레벨이 서버 최대 레벨을 넘는 경우도 SO를 쓸 이유로 본다.
        try
        {
            List<UpgradeSpec> specs = new List<UpgradeSpec>(dto.specs.Count);
            foreach (UpgradeSpecDTO row in dto.specs)
            {
                specs.Add(UpgradeSpec.FromDto(row));
            }

            _upgrades = BuildUpgrades(specs, "서버 테이블");
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"업그레이드 서버 테이블이 올바르지 않아 SO를 쓴다. {exception.Message}", this);
            return false;
        }
    }

    // 기획 값 목록의 줄마다 저장된 레벨로 업그레이드를 만든다. 다섯 종류가 한 번씩 있지 않으면 예외를 던진다.
    private Dictionary<UpgradeType, Upgrade> BuildUpgrades(IEnumerable<UpgradeSpec> specs, string sourceName)
    {
        // 줄마다 저장된 레벨의 Upgrade를 불러오고, 이미 있는 종류는 겹친 것으로 모아 둔다.
        Dictionary<UpgradeType, Upgrade> upgrades = new Dictionary<UpgradeType, Upgrade>();
        List<UpgradeType> duplicated = new List<UpgradeType>();
        foreach (UpgradeSpec spec in specs)
        {
            // 정의되지 않은 값이나 개수용 Length는 업그레이드 종류가 아니다.
            if (spec.Type < 0 || spec.Type >= UpgradeType.Length)
            {
                throw new InvalidOperationException($"{sourceName}에 유효하지 않은 업그레이드 종류가 있습니다: {spec.Type}");
            }

            if (!upgrades.TryAdd(spec.Type, _repository.Load(spec)))
            {
                duplicated.Add(spec.Type);
            }
        }

        // 다섯 종류 중 목록에 없는 것을 모은다. 개수용 Length는 종류가 아니므로 제외한다.
        List<UpgradeType> missing = new List<UpgradeType>();
        for (UpgradeType type = 0; type < UpgradeType.Length; type++)
        {
            if (!upgrades.ContainsKey(type))
            {
                missing.Add(type);
            }
        }

        // 빠졌거나 겹친 종류가 있으면 무엇인지 적어 예외를 던진다.
        if (missing.Count > 0 || duplicated.Count > 0)
        {
            throw new InvalidOperationException(
                $"{sourceName}에는 업그레이드 종류가 한 번씩 있어야 합니다. 빠진 종류: [{string.Join(", ", missing)}], 겹친 종류: [{string.Join(", ", duplicated)}]");
        }

        return upgrades;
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
