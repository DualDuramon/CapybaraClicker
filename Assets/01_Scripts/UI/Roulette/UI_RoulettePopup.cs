using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 룰렛 창. 열 때 휠을 기본 각도로 두고 칸 수량과 남은 횟수를 그린다. 돌리기를 누르면 결과를 먼저 확정·저장하고, 휠이 멈춘 뒤에 화면(젬, 남은 횟수, 레드닷, 결과 문구)을 바꾼다. CloseButton으로만 닫는다.
public class UI_RoulettePopup : MonoBehaviour
{
    private const string NoSpinsLeftMessage = "내일 다시 돌릴 수 있어요";

    // 회전 시간(초)과 멈추기 전에 더 도는 바퀴 수.
    private const float SpinDuration = 3f;
    private const int ExtraTurns = 3;

    // 칸 하나의 각도. 칸 i의 중심은 위쪽에서 시계 반대 방향으로 30 + 60 * i도에 있다.
    private const float SlotAngle = 60f;
    private const float FirstSlotCenterAngle = 30f;

    // Wheel. 돌리는 대상이다.
    [SerializeField] private RectTransform _wheel;
    // Amount0~Amount5 순서.
    [SerializeField] private TextMeshProUGUI[] _amountTexts;
    [SerializeField] private Button _spinButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private TextMeshProUGUI _remainingText;
    [SerializeField] private TextMeshProUGUI _messageText;
    // 회전 중 젬 표시를 보류할 HUD의 UI_Currency.
    [SerializeField] private UI_Currency _currency;
    // 회전 중 레드닷을 보류할 HUD의 UI_RouletteButton.
    [SerializeField] private UI_RouletteButton _rouletteButton;

    private SpinRouletteUseCase _spinUseCase;

    // 프리팹에 놓인 휠의 기본 각도. 창을 열 때마다 이 각도로 되돌린다.
    private Quaternion _defaultWheelRotation;

    // 휠이 돌고 있는 동안 true. 이 동안은 남은 횟수와 버튼을 그리지 않는다.
    private bool _isSpinning;

    // 창을 연다. 루트 오브젝트를 켠다.
    public void Open()
    {
        // 꺼져 있던 창을 켠다. 켜질 때 OnEnable이 휠과 문구를 그린다.
        gameObject.SetActive(true);
    }

    // 처음 켜질 때 한 번, 유스케이스를 만들고 휠의 기본 각도를 기억한다. 창은 꺼진 채로 시작해서 Awake → OnEnable → Start 순서로 불린다.
    private void Awake()
    {
        // 유스케이스를 만들고 휠의 기본 각도를 적어 둔다.
        _spinUseCase = new SpinRouletteUseCase();
        _defaultWheelRotation = _wheel.localRotation;
    }

    // 버튼과 룰렛 변경을 구독한다.
    private void Start()
    {
        // 창은 닫기 버튼으로만 닫고, 돌리기 버튼으로 돌린다.
        _closeButton.onClick.AddListener(Close);
        _spinButton.onClick.AddListener(OnSpinButtonClicked);

        // 로그인하지 않아 기록이 없으면 구독하지 않는다.
        if (RouletteManager.Instance == null || RouletteManager.Instance.Get() == null)
        {
            return;
        }

        // 룰렛 기록이 바뀔 때 다시 그리도록 구독한다.
        RouletteManager.Instance.OnRouletteChanged += OnRouletteChanged;
    }

    // 구독을 해제한다.
    private void OnDestroy()
    {
        // Start에서 구독한 이벤트를 해제한다. 매니저가 먼저 파괴된 경우는 건너뛴다.
        if (RouletteManager.Instance != null)
        {
            RouletteManager.Instance.OnRouletteChanged -= OnRouletteChanged;
        }
    }

    // 열 때마다 휠을 기본 각도로 두고 칸 수량, 남은 횟수, 안내 문구를 그린다.
    private void OnEnable()
    {
        // 로그인하지 않아 기록이 없으면 그리지 않는다.
        if (RouletteManager.Instance == null || RouletteManager.Instance.Get() == null)
        {
            return;
        }

        // 휠을 기본 각도로 되돌린다.
        _wheel.localRotation = _defaultWheelRotation;

        // 칸마다 데이터 수량을 적는다. 빈 칸은 비우고, 음수는 "-5", 0은 "0"으로 쓴다.
        IReadOnlyList<RouletteSlot> slots = RouletteManager.Instance.GetSlots();
        for (int i = 0; i < _amountTexts.Length && i < slots.Count; i++)
        {
            _amountTexts[i].text = slots[i].IsEmpty ? string.Empty : slots[i].Amount.ToString("N0", CultureInfo.InvariantCulture);
        }

        // 남은 횟수와 버튼을 그리고, 다 썼으면 내일 오라고 안내한다.
        RefreshRemaining();
        _messageText.text = RouletteManager.Instance.GetRemaining() > 0 ? string.Empty : NoSpinsLeftMessage;
    }

    // 회전 중에 창이 꺼지는 예외(씬 전환 등)가 와도 HUD가 멈춘 채로 남지 않게 보류를 푼다.
    private void OnDisable()
    {
        // 회전 중이 아니면 할 일이 없다.
        if (!_isSpinning)
        {
            return;
        }

        // 보류를 풀고 회전 중 표시를 끈다. 꺼지면 코루틴은 멈춘다.
        _isSpinning = false;
        ReleaseHolds();
        _closeButton.interactable = true;
    }

    // 돌리기를 누르면 보류 → 확정·저장 → 연출 순서로 처리한다. 보류를 Execute보다 먼저 걸어야 화면이 미리 바뀌지 않는다.
    private void OnSpinButtonClicked()
    {
        // 이미 도는 중이거나 돌릴 수 없으면 아무 일도 하지 않는다.
        if (_isSpinning || !_spinUseCase.CanExecute())
        {
            return;
        }

        // 직전 결과 문구를 지우고 버튼을 막고 회전 중 표시를 켠다.
        _messageText.text = string.Empty;
        _spinButton.interactable = false;
        _closeButton.interactable = false;
        _isSpinning = true;

        // 확정 전에 HUD 젬과 레드닷을 고정한다.
        _currency.HoldGem();
        _rouletteButton.HoldRedDot();

        // 칸을 뽑고 횟수·젬을 확정해 저장한다. 실패하면 보류를 풀고 되돌린다.
        RouletteSpinResult result = _spinUseCase.Execute();
        if (!result.IsSuccess)
        {
            _isSpinning = false;
            ReleaseHolds();
            _closeButton.interactable = true;
            RefreshRemaining();
            return;
        }

        // 뽑힌 칸이 Pin 아래에 오도록 약 3초 돌린다.
        StartCoroutine(SpinRoutine(result));
    }

    // 휠을 한 바퀴 이상 돌리다가 서서히 느려지며 뽑힌 칸이 Pin 아래에 오도록 멈추고, 멈추면 화면을 바꾼다.
    private IEnumerator SpinRoutine(RouletteSpinResult result)
    {
        // 칸 중심을 Pin(위쪽)으로 가져오려면 시계 방향으로 그 각도만큼 돈다. 거기에 몇 바퀴를 더한다.
        float startAngle = _defaultWheelRotation.eulerAngles.z;
        float slotCenterAngle = FirstSlotCenterAngle + SlotAngle * result.SlotIndex;
        float targetAngle = startAngle - slotCenterAngle - 360f * ExtraTurns;

        // timeScale과 무관하게 흐르는 시간으로 점점 느려지는 곡선을 따라 돌린다.
        float elapsed = 0f;
        while (elapsed < SpinDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / SpinDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            _wheel.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(startAngle, targetAngle, eased));
            yield return null;
        }

        // 정확히 뽑힌 칸에서 멈춘다.
        _wheel.localRotation = Quaternion.Euler(0f, 0f, targetAngle);

        // 보류를 풀고 회전 중 표시를 끈 뒤, 남은 횟수·버튼과 결과 문구를 한 번에 바꾼다.
        _isSpinning = false;
        ReleaseHolds();
        _closeButton.interactable = true;
        RefreshRemaining();
        ShowResultMessage(result);
    }

    // 룰렛 기록이 바뀌면 다시 그린다. 회전 중에는 그리지 않고 멈춘 뒤 한 번 그린다.
    private void OnRouletteChanged(IReadOnlyRouletteSpins spins)
    {
        // 회전 중이면 무시한다.
        if (_isSpinning)
        {
            return;
        }

        RefreshRemaining();
    }

    // 남은 횟수 문구와 돌리기 버튼을 그린다.
    private void RefreshRemaining()
    {
        // 남은 횟수를 N/3으로 적고, 돌릴 수 있을 때만 돌리기 버튼을 켠다.
        _remainingText.text = $"남은 횟수: {RouletteManager.Instance.GetRemaining()}/{RouletteSpins.DailySpinCount}";
        _spinButton.interactable = _spinUseCase.CanExecute();
    }

    // 받은 양이 있으면 결과 문구를 띄운다. 꽝과 벌칙 문구는 다음 태스크에서 다룬다.
    private void ShowResultMessage(RouletteSpinResult result)
    {
        // 양수면 받은 젬 수를 적는다.
        if (result.AppliedAmount > 0)
        {
            _messageText.text = $"젬 {result.AppliedAmount.ToString("N0", CultureInfo.InvariantCulture)}개 획득!";
        }
    }

    // HUD 젬과 레드닷의 보류를 푼다.
    private void ReleaseHolds()
    {
        // 이미 파괴된 HUD는 건너뛴다.
        if (_currency != null)
        {
            _currency.ReleaseGem();
        }

        if (_rouletteButton != null)
        {
            _rouletteButton.ReleaseRedDot();
        }
    }

    // 회전 중이 아닐 때 루트 오브젝트를 끈다.
    private void Close()
    {
        // 회전 중에는 닫지 않는다. 버튼도 막혀 있다.
        if (_isSpinning)
        {
            return;
        }

        // 창을 끈다.
        gameObject.SetActive(false);
    }
}
