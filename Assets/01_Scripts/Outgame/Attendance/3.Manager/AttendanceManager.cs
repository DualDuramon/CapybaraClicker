using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// 출석 보상 테이블과 출석 상태를 들고, 수령에 성공하거나 날짜가 바뀌면 이벤트로 알리는 매니저.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    private const string LoginSceneName = "LoginScene";

    [SerializeField] private string _rewardTableUrl = "http://10.20.0.19:8000/table/attendance_reward";

    // 서버 테이블을 받지 못했을 때 대신 쓸 보상 테이블.
    [SerializeField] private AttendanceRewardTableSO _fallbackRewardTable;

    private IAttendanceRepository _repository;
    private IAttendanceRewardTableRepository _rewardTableRepository;
    private IClock _clock;
    private Attendance _attendance;
    private AttendanceRewardTable _rewardTable;

    public bool IsReady => _attendance != null && _rewardTable != null;

    // 마지막으로 본 오늘 날짜. Awake에서 시계로 채우고 Update에서 비교한다.
    private DateTime _lastSeenDate;

    // 시계가 알려 주는 오늘 날짜(시·분 없음).
    private DateTime Today => _clock.Now.Date;

    // 출석이 바뀌면 알린다. UI는 이 이벤트를 구독하고, 매니저는 UI를 모른다.
    public event Action<IReadOnlyAttendance> OnAttendanceChanged;

    // 시계를 만들고 로그인한 계정의 출석 기록을 UI가 시작되기 전에 불러오며, 보상 테이블 로드를 시작한다.
    protected override void Awake()
    {
        base.Awake();

        // 중복 인스턴스라 파괴되는 중이면 검사하지 않는다.
        if (Instance != this)
        {
            return;
        }

        // 시계를 만든다.
        _clock = new SystemClock();

        // 로그인한 이메일이 없으면(로그인 없이 GameScene을 바로 연 경우) 계정별 저장 키를 만들 수 없다. 경고를 남기고 LoginScene을 연다.
        if (AccountManager.Instance == null || !AccountManager.Instance.IsSignedIn)
        {
            Debug.LogWarning("로그인한 이메일이 없어 출석을 불러오지 못한다. LoginScene을 연다.");
            SceneManager.LoadScene(LoginSceneName);
            return;
        }

        // 로그인한 이메일로 저장소를 정하고 저장된 출석을 불러온다. UI의 Start보다 먼저라 첫 Refresh에 반영된다.
        _repository = new PlayerPrefsAttendanceRepository(AccountManager.Instance.Email);
        _attendance = _repository.Load();
        _rewardTableRepository = new HttpAttendanceRewardTableRepository(_rewardTableUrl);

        // 마지막으로 본 날짜를 지금 날짜로 채운다. 첫 프레임에 거짓 날짜 갱신이 일어나지 않게 한다.
        _lastSeenDate = Today;

        // 보상 테이블을 비동기로 불러온다. 응답을 기다리지 않고 Awake를 끝낸다.
        LoadRewardTable();
    }

    // 서버 테이블(DTO)을 먼저 쓰고, 실패하면 SO로 대신 채운다. 준비되면 UI에 알린다.
    private async void LoadRewardTable()
    {
        // 서버에서 DTO를 받아 검증한다. 네트워크·JSON·검증 실패는 모두 SO로 대신 채울 이유로 본다.
        try
        {
            AttendanceRewardTableDTO dto = await _rewardTableRepository.LoadAsync();
            _rewardTable = AttendanceRewardTable.FromDto(dto);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"출석 보상 서버 테이블을 쓰지 못해 SO로 대신 채운다. ({_rewardTableUrl}) {exception.Message}", this);
        }

        // 기다리는 동안 씬이 바뀌어 파괴됐으면 알리지 않는다.
        if (this == null)
        {
            return;
        }

        // 서버 테이블이 없으면 SO로 대신 채운다. SO도 쓸 수 없으면 출석을 잠근 상태로 둔다.
        if (_rewardTable == null)
        {
            try
            {
                _rewardTable = AttendanceRewardTable.FromSO(_fallbackRewardTable);
            }
            catch (FormatException exception)
            {
                Debug.LogWarning($"출석 보상 SO도 쓸 수 없어 출석을 잠근다. {exception.Message}", this);
                return;
            }
        }

        // 사용 가능한 상태가 됐음을 UI에 알린다.
        OnAttendanceChanged?.Invoke(_attendance);
    }

    // 매 프레임 날짜가 바뀌었는지 보고, 바뀌었으면 UI에 알린다. 수령을 기록하지 않으므로 저장하지 않는다.
    private void Update()
    {
        // 로그인하지 않아 출석이나 시계가 없으면 아무것도 하지 않는다.
        if (_attendance == null || _clock == null)
        {
            return;
        }

        // 날짜가 그대로면 끝낸다.
        if (Today == _lastSeenDate)
        {
            return;
        }

        // 바뀐 날짜를 기억하고 UI에 알린다.
        _lastSeenDate = Today;
        OnAttendanceChanged?.Invoke(_attendance);
    }

    // n일차(1~7)의 보상.
    public Currency GetReward(int day)
    {
        if (!IsReady)
        {
            throw new InvalidOperationException("출석 보상 테이블이 준비되지 않았습니다.");
        }

        // 일차 범위 검사와 읽기는 테이블에 맡긴다.
        return _rewardTable.GetReward(day);
    }

    // 읽기 전용 출석.
    public IReadOnlyAttendance Get()
    {
        // 원본을 내주지 않고 읽기 전용 약속으로만 내준다.
        return _attendance;
    }

    // 지금 시각 기준 판정.
    public AttendanceStatus GetStatus()
    {
        // 시계의 오늘 날짜로 판정한다.
        return _attendance.GetStatus(Today);
    }

    // 지금 시각 기준 받을 칸.
    public int GetNextDay()
    {
        // 시계의 오늘 날짜로 받을 칸을 구한다.
        return _attendance.GetNextDay(Today);
    }

    // 지금 시각 기준 체크 칸 수.
    public int GetCheckedCount()
    {
        // 시계의 오늘 날짜로 체크 칸 수를 구한다.
        return _attendance.GetCheckedCount(Today);
    }

    // 지금 시각으로 수령을 기록한다. 받을 수 없으면 false이고 저장도 알림도 하지 않는다. 성공하면 저장한 뒤 OnAttendanceChanged를 일으킨다.
    public bool TryClaim()
    {
        // 누른 시점의 날짜로 수령을 시도하고, 받을 수 없으면 알리지 않고 끝낸다.
        if (!IsReady || !_attendance.TryClaim(Today))
        {
            return false;
        }

        // 바뀐 출석을 먼저 저장소에 기록한다.
        _repository.Save(_attendance);

        // 바뀐 출석을 UI에 알린다.
        OnAttendanceChanged?.Invoke(_attendance);
        return true;
    }
}
