
public class PlayerDataManager : SingletonBehaviour<PlayerDataManager>
{
    private PlayerDataRepository _dataRepository;

    public ICurrencyRepository CurrencyRepository => _dataRepository;
    public IUpgradeRepository UpgradeRepository => _dataRepository;


    protected override void Awake()
    {
        base.Awake();
        _dataRepository = new PlayerDataRepository();

        DontDestroyOnLoad(gameObject);
    }
}