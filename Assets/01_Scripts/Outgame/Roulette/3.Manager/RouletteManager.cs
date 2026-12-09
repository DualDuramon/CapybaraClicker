using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 룰렛 테이블과 사용 기록을 들고, 기록이 바뀌면 이벤트로 알리는 매니저.
public class RouletteManager : SingletonBehaviour<RouletteManager>
{
    private const string LoginSceneName = "LoginScene";

    [SerializeField] private RouletteTableSO _table;

    private IRouletteRepository _repository;
    private IClock _clock;
    private IRandomSource _random;
    private RouletteSpins _spins;

    // 시계가 알려 주는 오늘 날짜(시·분 없음).
    private DateTime Today => _clock.Now.Date;

    // 사용 기록이 바뀌면 알린다. UI는 이 이벤트를 구독하고, 매니저는 UI를 모른다.
    public event Action<IReadOnlyRouletteSpins> OnRouletteChanged;

    // 테이블 연결을 확인하고 경고를 남긴 뒤, 시계를 만들고 로그인한 계정의 저장된 기록을 불러온다. UI의 Start보다 먼저 끝난다.
    protected override void Awake()
    {
        base.Awake();

        // 중복 인스턴스라 파괴되는 중이면 준비하지 않는다.
        if (Instance != this)
        {
            return;
        }

        // 테이블이 연결되지 않은 것은 데이터 오류가 아니라 씬 설정 오류라 예외로 드러낸다.
        if (_table == null)
        {
            throw new InvalidOperationException("RouletteManager에 RouletteTableSO가 연결되지 않았습니다.");
        }

        // 데이터 오류는 돌리기를 막지 않고 경고만 남긴다.
        _table.LogWarnings();

        // 시계와 난수 공급원을 만든다.
        _clock = new SystemClock();
        _random = new UnityRandomSource();

        // 로그인한 이메일이 없으면 계정별 저장 키를 만들 수 없다. 경고를 남기고 LoginScene을 연다.
        if (AccountManager.Instance == null || !AccountManager.Instance.IsSignedIn)
        {
            Debug.LogWarning("로그인한 이메일이 없어 룰렛 기록을 불러오지 못한다. LoginScene을 연다.");
            SceneManager.LoadScene(LoginSceneName);
            return;
        }

        // 로그인한 이메일로 저장소를 정하고 저장된 기록을 불러온다.
        _repository = new PlayerPrefsRouletteRepository(AccountManager.Instance.Email);
        _spins = _repository.Load();
    }

    // 읽기 전용 사용 기록. 로그인 전이면 null.
    public IReadOnlyRouletteSpins Get()
    {
        // 원본을 내주지 않고 읽기 전용 약속으로만 내준다.
        return _spins;
    }

    // 지금 시각 기준 판정.
    public RouletteStatus GetStatus()
    {
        // 시계의 오늘 날짜로 판정한다.
        return _spins.GetStatus(Today);
    }

    // 지금 시각 기준 남은 횟수.
    public int GetRemaining()
    {
        // 시계의 오늘 날짜로 남은 횟수를 구한다.
        return _spins.GetRemaining(Today);
    }

    // 보정한 6칸.
    public IReadOnlyList<RouletteSlot> GetSlots()
    {
        // 보정은 테이블에 맡긴다.
        return _table.GetSlots();
    }

    // 칸을 뽑는다. 상태를 바꾸지 않고 저장도 알림도 하지 않는다. 뽑을 칸이 없으면 -1.
    public int Draw()
    {
        // 난수 공급원이 준 값으로 테이블에서 뽑는다.
        return _table.Pick(_random.NextDouble());
    }

    // 지금 시각으로 횟수를 차감한다. 돌릴 수 없으면 false이고 저장도 알림도 하지 않는다. 성공하면 저장한 뒤 OnRouletteChanged를 일으킨다.
    public bool TryConsume()
    {
        // 누른 시점의 날짜로 차감을 시도하고, 못 하면 알리지 않고 끝낸다.
        if (!_spins.TryConsume(Today))
        {
            return false;
        }

        // 바뀐 기록을 먼저 저장소에 기록한다.
        _repository.Save(_spins);

        // 바뀐 기록을 UI에 알린다.
        OnRouletteChanged?.Invoke(_spins);
        return true;
    }
}
