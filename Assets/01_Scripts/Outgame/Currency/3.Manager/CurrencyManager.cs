using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    private const string LoginSceneName = "LoginScene";

    // 매니저의 역할은 재화 데이터들을 관리(BREAD = Browse, Read, Edit, Add, Delete 를 지키기)
    // Add = 데이터 추가임. gem을얻고 gold를 얻는건 edit에 가깝다

    // 재화 종류를 인덱스로 쓰는 잔액 배열. Awake에서 모든 칸을 저장소 값으로 채운다.
    private readonly Currency[] _balances = new Currency[(int)CurrencyType.Length];

    private ICurrencyRepository _repository;

    public Currency Get(CurrencyType type) => _balances[(int)type];

    //골드나 젬이 바뀌면 알린다. UI는 이 이벤트를 구독하고, 매니저는 UI를 모른다.
    public event Action OnCurrencyChanged;

    protected override void Awake()
    {
        base.Awake();

        //중복 인스턴스라 파괴되는 중이면 저장된 값을 불러오지 않는다.
        if (Instance != this)
        {
            return;
        }

        //로그인한 이메일이 없으면(로그인 없이 GameScene을 바로 연 경우) 계정별 저장 키를 만들 수 없다. 경고를 남기고 LoginScene을 연다.
        if (AccountManager.Instance == null || !AccountManager.Instance.IsSignedIn)
        {
            Debug.LogWarning("로그인한 이메일이 없어 재화를 불러오지 못한다. LoginScene을 연다.");
            SceneManager.LoadScene(LoginSceneName);
            return;
        }

        //로그인한 이메일로 저장소를 정하고, 저장된 잔액을 재화 종류마다 불러온다. UI의 Start보다 먼저라 첫 Refresh에 반영된다.
        //_repository = new PlayerPrefsCurrencyRepository(AccountManager.Instance.Email);
        _repository = PlayerDataManager.Instance.CurrencyRepository;

        for (int i = 0; i < _balances.Length; i++)
        {
            _balances[i] = _repository.Load((CurrencyType)i);
        }
    }

    //재화 추가 범용 함수
    public bool TryAddCurrency(CurrencyType type, double amount)
    {
        //정의되지 않은 종류, 음수, 유한하지 않은 값(NaN, 무한대)이면 Currency를 만들 수 없으므로 더하지 않는다.
        if (type < 0 || type >= CurrencyType.Length || amount < 0 || !double.IsFinite(amount))
        {
            return false;
        }

        //더한 결과가 표현 범위를 넘어 무한대가 되는 경우도 막는다.
        int index = (int)type;
        if (!double.IsFinite(_balances[index].Amount + amount))
        {
            return false;
        }

        //얻은 재화를 잔액에 더하고 저장소에 기록한다.
        _balances[index] += new Currency(type, amount);
        _repository.Save(_balances[index]);

        //바뀐 것을 UI에 알린다.
        OnCurrencyChanged?.Invoke();
        return true;
    }

    //재화 차감 범용 함수. 잔액이 모자라면 아무것도 바꾸지 않고 false를 돌려준다.
    public bool TrySpend(Currency cost)
    {
        //같은 종류의 잔액보다 비용이 크면 모자라므로 차감하지 않는다. Currency는 만들 때 값이 검증돼 있다.
        int index = (int)cost.Type;
        if (_balances[index].CompareTo(cost) < 0)
        {
            return false;
        }

        //비용을 잔액에서 빼고 저장소에 기록한다.
        _balances[index] -= cost;
        _repository.Save(_balances[index]);

        //바뀐 것을 UI에 알린다.
        OnCurrencyChanged?.Invoke();
        return true;
    }
}
