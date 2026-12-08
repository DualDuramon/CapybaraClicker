# 이슈 3. 출석 기록 저장

> 기준 문서: [issues.md](issues.md), [prd.md](prd.md)

## 시그니처

### 파일 자리

| 타입 | 계층 | 파일 |
| --- | --- | --- |
| `IAttendanceRepository` | 4.Domain | `Assets/01_Scripts/Outgame/Attendance/4.Domain/IAttendanceRepository.cs` |
| `PlayerPrefsAttendanceRepository` | 5.Repository | `Assets/01_Scripts/Outgame/Attendance/5.Repository/PlayerPrefsAttendanceRepository.cs` |
| `AttendanceManager` (수정) | 3.Manager | `Assets/01_Scripts/Outgame/Attendance/3.Manager/AttendanceManager.cs` |

`Attendance`, `IReadOnlyAttendance`, `ClaimAttendanceRewardUseCase`, UI 세 클래스는 바꾸지 않는다. 수령 직후 저장은 `AttendanceManager.TryClaim` 안에서 하므로 유스케이스는 그대로다.

### 선언

```csharp
// 출석을 저장하고 불러오는 약속. 저장 방식(PlayerPrefs, 서버 등)은 구현체가 정한다.
public interface IAttendanceRepository
{
    void Save(Attendance attendance);
    Attendance Load();
}
```

```csharp
// PlayerPrefs에 출석 기록(받은 칸 수, 마지막 수령 날짜)을 저장하고 불러오는 저장소. 모든 키 앞에 이메일을 붙여 계정마다 따로 저장한다.
// 다른 저장소와 달리 Save 안에서 PlayerPrefs.Save()를 바로 불러 디스크에 기록한다. 수령 직후 앱이 강제로 꺼져도 같은 칸을 다시 받지 못하게 하기 위해서다(ADR-4).
public class PlayerPrefsAttendanceRepository : IAttendanceRepository
{
    private const string KeyPrefix = "Attendance_";            // {이메일}_Attendance_ClaimedCount, {이메일}_Attendance_LastClaimDate
    private const string DateFormat = "yyyy-MM-dd";            // CultureInfo.InvariantCulture로 쓰고 읽는다.

    private readonly string _email;

    // 이메일이 null, 빈 문자열, 공백뿐이면 계정을 구분할 수 없으므로 만들지 않는다.
    public PlayerPrefsAttendanceRepository(string email);

    // 받은 칸 수와 마지막 수령 날짜를 쓰고 PlayerPrefs.Save()를 부른다. 날짜가 없으면(0칸) 날짜 키를 지운다.
    public void Save(Attendance attendance);

    // 저장된 기록으로 Attendance를 만든다. 키가 없으면 0칸, 날짜 없음. 값이 깨졌으면 경고를 남기고 0칸, 날짜 없음.
    public Attendance Load();
}
```

```csharp
// 출석 매니저(이슈 1·2의 멤버는 그대로). Awake에서 로그인을 확인하고 저장소로 출석을 불러오며, 수령에 성공하면 저장한 뒤 알린다.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    private const string LoginSceneName = "LoginScene";

    private IAttendanceRepository _repository;

    // (기존 테이블 검사와 시계 생성 뒤에) 로그인하지 않았으면 경고를 남기고 LoginScene을 연 뒤 끝낸다.
    // 로그인했으면 AccountManager.Instance.Email로 PlayerPrefsAttendanceRepository를 만들고 _attendance = _repository.Load().
    protected override void Awake();

    // (기존 흐름 그대로) 수령에 성공하면 _repository.Save(_attendance)를 먼저 하고 그다음 OnAttendanceChanged를 일으킨다.
    public bool TryClaim();
}
```

### 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `PlayerPrefsAttendanceRepository` 생성자 | 이메일이 `null`, 빈 문자열, 공백뿐 | `ArgumentException` |
| `PlayerPrefsAttendanceRepository.Load` | 키가 하나도 없음 | 0칸, 날짜 없음 (경고 없음) |
| `PlayerPrefsAttendanceRepository.Load` | 저장된 칸 수가 0보다 작거나 7보다 큼 | 경고 로그 한 번, 0칸, 날짜 없음 |
| `PlayerPrefsAttendanceRepository.Load` | 저장된 날짜를 `yyyy-MM-dd`로 읽을 수 없음 | 경고 로그 한 번, 0칸, 날짜 없음 |
| `PlayerPrefsAttendanceRepository.Load` | 칸 수 1 이상인데 날짜 키 없음 | 경고 로그 한 번, 0칸, 날짜 없음 |
| `PlayerPrefsAttendanceRepository.Load` | 칸 수 0인데 날짜 있음 | 경고 로그 한 번, 0칸, 날짜 없음 |
| `AttendanceManager.Awake` | 로그인하지 않음(`AccountManager.Instance`가 없거나 `IsSignedIn`이 `false`) | 경고 로그와 LoginScene 열기 (싱글톤이라 Play로 확인) |
| `AttendanceManager.TryClaim` | 받을 수 없음 | `false`, 저장 없음, 이벤트 없음 (이슈 2와 같다, Play로 확인) |

### PRD와 다르게 정한 것

없음. ADR-4를 그대로 따른다. ADR-4가 정하지 않은 것 하나만 보충한다: `Save`할 때 날짜가 없으면(0칸) 이전에 저장된 날짜 키가 남아 `Load`가 깨진 값으로 보지 않도록 날짜 키를 지운다.

## Play로 확인

- [ ] Given 오늘 1일차를 받았을 때
  When Play를 멈췄다가 다시 시작해 로그인하고 창을 열면
  Then 1일차에 체크가 있고, `ClaimButton`은 누를 수 없다.
- [ ] Given 수령 직후일 때
  When 에디터를 강제로 종료하고 다시 열면
  Then 출석 기록이 남아 있다.
- [ ] Given 계정 A로 1일차를 받았을 때
  When 계정 B로 로그인해 창을 열면
  Then B는 1일차를 받을 수 있는 상태다.
- [ ] Given 로그인하지 않았을 때
  When GameScene을 바로 Play하면
  Then 경고가 남고 LoginScene이 열린다.

## 테스트 시나리오

- 테스트 파일: `Assets/01_Scripts/Tests/Editor/Attendance/PlayerPrefsAttendanceRepositoryTests.cs`
- 준비 방법
  - 테스트 전용 이메일(예: `attendance-test-a@test.com`, `attendance-test-b@test.com`)을 쓰고, `[SetUp]`과 `[TearDown]`에서 두 키(`{이메일}_Attendance_ClaimedCount`, `{이메일}_Attendance_LastClaimDate`)를 지운다.
  - 깨진 값은 `PlayerPrefs.SetInt`/`SetString`으로 키를 직접 써서 만든다. 경고는 `LogAssert.Expect(LogType.Warning, ...)`로 확인한다.
  - 날짜는 `new DateTime(2026, 12, 8)`처럼 넘긴다.
- 싱글톤 매니저(`AttendanceManager.Awake`, `TryClaim`의 저장)와 UI는 EditMode에서 돌릴 수 없어 시나리오를 만들지 않는다. 위 Play로 확인에서 맡는다.
- `PlayerPrefs.Save()`가 디스크에 쓰는 것은 EditMode에서 확인할 수 없다. 위 Play로 확인의 강제 종료 항목에서 맡는다.

### 정상

- [x] [정상] `PlayerPrefsAttendanceRepository 생성자` — 이메일 `attendance-test-a@test.com`으로 만들면 예외 없이 만들어진다
- [x] [정상] `PlayerPrefsAttendanceRepository.Load` — 저장된 키가 없으면 `ClaimedCount`는 0이다
- [x] [정상] `PlayerPrefsAttendanceRepository.Load` — 저장된 키가 없으면 `LastClaimDate`는 `null`이다
- [x] [정상] `PlayerPrefsAttendanceRepository.Load` — 3칸, 2026-12-08인 출석을 `Save`한 뒤 같은 이메일로 `Load`하면 `ClaimedCount`는 3이다
- [x] [정상] `PlayerPrefsAttendanceRepository.Load` — 3칸, 2026-12-08인 출석을 `Save`한 뒤 같은 이메일로 `Load`하면 `LastClaimDate`는 2026-12-08이다
- [x] [정상] `PlayerPrefsAttendanceRepository.Save` — 3칸, 2026-12-08인 출석을 `Save`하면 `PlayerPrefs`의 `attendance-test-a@test.com_Attendance_ClaimedCount` 값이 3이다
- [x] [정상] `PlayerPrefsAttendanceRepository.Save` — 3칸, 2026-12-08인 출석을 `Save`하면 `PlayerPrefs`의 `attendance-test-a@test.com_Attendance_LastClaimDate` 값이 문자열 `2026-12-08`이다
- [x] [정상] `PlayerPrefsAttendanceRepository.Save` — 3칸, 2026-12-08을 `Save`한 뒤 4칸, 2026-12-09를 `Save`하고 `Load`하면 `ClaimedCount`는 4다
- [x] [정상] `PlayerPrefsAttendanceRepository.Save` — 3칸, 2026-12-08을 `Save`한 뒤 4칸, 2026-12-09를 `Save`하고 `Load`하면 `LastClaimDate`는 2026-12-09다
- [x] [정상] `PlayerPrefsAttendanceRepository.Load` — 이메일 A(`attendance-test-a@test.com`)로 3칸, 2026-12-08을 `Save`하고 이메일 B(`attendance-test-b@test.com`)로 `Load`하면 `ClaimedCount`는 0이다
- [x] [정상] `PlayerPrefsAttendanceRepository.Load` — 이메일 A로 3칸, 2026-12-08을 `Save`하고 이메일 B로 `Load`하면 `LastClaimDate`는 `null`이다

### 경계

- [x] [경계] `PlayerPrefsAttendanceRepository.Save` — 3칸, 2026-12-08을 `Save`한 뒤 0칸, 날짜 없음(받은 칸 수의 아래 끝)을 `Save`하고 `Load`하면 `ClaimedCount`는 0이다
- [x] [경계] `PlayerPrefsAttendanceRepository.Save` — 3칸, 2026-12-08을 `Save`한 뒤 0칸, 날짜 없음을 `Save`하고 `Load`하면 `LastClaimDate`는 `null`이고 경고 로그는 남지 않는다
- [x] [경계] `PlayerPrefsAttendanceRepository.Load` — 1칸, 2026-12-08을 `Save`한 뒤 `Load`하면 `ClaimedCount`는 1이다
- [x] [경계] `PlayerPrefsAttendanceRepository.Load` — 7칸, 2026-12-08(받은 칸 수의 위 끝)을 `Save`한 뒤 `Load`하면 `ClaimedCount`는 7이다
- [x] [경계] `PlayerPrefsAttendanceRepository.Load` — 7칸, 2026-12-08을 `Save`한 뒤 `Load`하면 `LastClaimDate`는 2026-12-08이다
- [x] [경계] `PlayerPrefsAttendanceRepository.Save` — 현재 문화권이 `th-TH`(불기 연도)일 때 2026-12-08을 `Save`하면 날짜 키 값은 문자열 `2026-12-08`이다
- [x] [경계] `PlayerPrefsAttendanceRepository.Load` — 현재 문화권이 `th-TH`일 때 날짜 키가 `2026-12-08`이면 `LastClaimDate`는 2026-12-08이다

### 예외

- [x] [예외] `PlayerPrefsAttendanceRepository 생성자` — 이메일이 빈 문자열이면 `ArgumentException`을 던진다
- [x] [예외] `PlayerPrefsAttendanceRepository 생성자` — 이메일이 공백뿐(`"   "`)이면 `ArgumentException`을 던진다
- [x] [예외] `PlayerPrefsAttendanceRepository 생성자` — 이메일이 `null`이면 `ArgumentException`을 던진다
- [x] [예외] `PlayerPrefsAttendanceRepository.Load` — 저장된 칸 수가 9(위 끝 바로 밖)이고 날짜가 `2026-12-08`이면 경고 로그가 한 번 남는다
- [x] [예외] `PlayerPrefsAttendanceRepository.Load` — 저장된 칸 수가 9이고 날짜가 `2026-12-08`이면 `ClaimedCount`는 0이고 `LastClaimDate`는 `null`이다
- [x] [예외] `PlayerPrefsAttendanceRepository.Load` — 저장된 칸 수가 -1(아래 끝 바로 밖)이고 날짜가 `2026-12-08`이면 경고 로그가 한 번 남는다
- [x] [예외] `PlayerPrefsAttendanceRepository.Load` — 저장된 칸 수가 -1이고 날짜가 `2026-12-08`이면 `ClaimedCount`는 0이고 `LastClaimDate`는 `null`이다
- [x] [예외] `PlayerPrefsAttendanceRepository.Load` — 저장된 칸 수가 2이고 날짜가 `abc`이면 경고 로그가 한 번 남는다
- [x] [예외] `PlayerPrefsAttendanceRepository.Load` — 저장된 칸 수가 2이고 날짜가 `abc`이면 `ClaimedCount`는 0이고 `LastClaimDate`는 `null`이다
- [x] [예외] `PlayerPrefsAttendanceRepository.Load` — 저장된 칸 수가 2이고 날짜 키가 없으면 경고 로그가 한 번 남는다
- [x] [예외] `PlayerPrefsAttendanceRepository.Load` — 저장된 칸 수가 2이고 날짜 키가 없으면 `ClaimedCount`는 0이고 `LastClaimDate`는 `null`이다
- [x] [예외] `PlayerPrefsAttendanceRepository.Load` — 저장된 칸 수가 0이고 날짜가 `2026-12-08`이면 경고 로그가 한 번 남는다
- [x] [예외] `PlayerPrefsAttendanceRepository.Load` — 저장된 칸 수가 0이고 날짜가 `2026-12-08`이면 `ClaimedCount`는 0이고 `LastClaimDate`는 `null`이다

## 완료 조건 대조

| 완료 조건 (EditMode) | 맡는 시나리오 |
| --- | --- |
| 테스트 전용 이메일을 쓰고, 테스트가 끝나면 그 키를 지운다 | 준비 방법(`[SetUp]`/`[TearDown]`에서 두 키 삭제), 모든 시나리오에 적용 |
| 저장된 키가 없음 → `Load`하면 0칸, 날짜 없음 | `Load` 키 없음 `ClaimedCount` 0, `LastClaimDate` `null` |
| 3칸, 2026-12-08을 `Save` → 같은 이메일로 `Load`하면 3칸, 2026-12-08 | `Load` 저장 뒤 `ClaimedCount` 3, `LastClaimDate` 2026-12-08 (키 이름·날짜 형식은 `Save` 시나리오 2개, 문화권 경계 2개) |
| 이메일 A로 저장 → 이메일 B로 `Load`하면 0칸, 날짜 없음 | `Load` 이메일 B `ClaimedCount` 0, `LastClaimDate` `null` |
| 칸 수 9, 날짜 "abc", 칸 수 2인데 날짜 키 없음 → `Load`하면 경고 로그(`LogAssert.Expect`)와 0칸, 날짜 없음 | 예외 `Load` 9 / `abc` / 2+날짜 키 없음 각각의 경고 로그와 0칸·날짜 없음 (-1, 0칸+날짜는 더한 것) |
| 이메일이 빈 문자열 → 저장소를 만들면 예외 | 예외 생성자 빈 문자열 (공백뿐, `null`은 더한 것) |

(첫 행은 완료 조건 목록의 맨 앞 문장 "테스트 전용 이메일을 쓰고, 테스트가 끝나면 그 키를 지운다"이고, 테스트 작성 규칙이라 시나리오가 아니라 준비 방법에서 맡는다. 시나리오로 연결하는 EditMode 완료 조건은 나머지 5개다.)

## 자율 루프 STOP

- 일시: 2026-12-08
- 단계: Play 확인
- 이유: 실패 2개(항목 1, 3). 출석 창을 열면 `UI_AttendancePopup.Start()`(`UI_AttendancePopup.cs:46`)에서 `NullReferenceException`이 난다. `_claimButton`, `_messageText`와 슬롯 7칸의 `_highlight`, `_readyBg`, `_check`, `_doneCover`가 프리팹·씬에 연결되지 않았다. 이슈 2의 「Editor에서 할 일」이 그대로 남아 있어서다(이슈 2는 화면 연결 단계가 없던 스킬 버전으로 돌렸다). 이슈 3의 저장·불러오기와 계정 분리는 eval로 읽은 값이 맞았다.
  - 항목 1: 재시작 뒤 매니저는 `ClaimedToday`, `ClaimedCount=1`, PlayerPrefs도 남아 있었다. 그러나 팝업의 Check·DoneCover·ClaimButton·MessageText를 읽을 수 없었다. 스크린샷 `Logs/tdd-auto-loop/attendance-issue-3/play-1.png`
  - 항목 3: 계정 B는 `Claimable`, 받을 칸 1, `CanExecute` true였다. 화면 조건은 같은 예외로 확인하지 못했다. 스크린샷 `Logs/tdd-auto-loop/attendance-issue-3/play-3.png`
  - 통과: 항목 4(로그인 없이 GameScene을 Play하면 경고 후 LoginScene)
  - 확인 못 함: 항목 2(에디터 강제 종료). 수령 직후 PlayerPrefs의 두 키가 써져 있는 것까지는 읽었다.
- 지난 단계: 시나리오 OK(31개), Red OK, Green OK(1번째 시도, 127개 통과), 화면 연결 건너뜀(editor_tasks 없음), 완료 조건 검증 OK(EditMode 5/5)
- Editor 상태: Play 멈춤 확인, PlayerPrefs 되돌림 확인(테스트 계정 `autoloop@test.local`, `autoloop2@test.local` 키 삭제)
- 이어서 하려면: 이슈 2의 「Editor에서 할 일」(`UI_AttendancePopup` 프리팹 `_claimButton`·`_messageText`, `Slot1`~`Slot7`의 `_highlight`·`_readyBg`·`_check`·`_doneCover`)을 연결하고 저장한 뒤 이슈 3의 Play 확인과 Refactor부터 이어서 진행한다.
- 작업 트리: 커밋하지 않은 변경이 남아 있다(`git status --porcelain` 결과 아래)
  - ` M Assets/01_Scripts/Outgame/Attendance/3.Manager/AttendanceManager.cs`
  - ` M CapybaraClicker.slnx`
  - `?? Assets/01_Scripts/Outgame/Attendance/4.Domain/IAttendanceRepository.cs`
  - `?? Assets/01_Scripts/Outgame/Attendance/4.Domain/IAttendanceRepository.cs.meta`
  - `?? Assets/01_Scripts/Outgame/Attendance/5.Repository/PlayerPrefsAttendanceRepository.cs`
  - `?? Assets/01_Scripts/Outgame/Attendance/5.Repository/PlayerPrefsAttendanceRepository.cs.meta`
  - `?? Assets/01_Scripts/Tests/Editor/Attendance/PlayerPrefsAttendanceRepositoryTests.cs`
  - `?? Assets/01_Scripts/Tests/Editor/Attendance/PlayerPrefsAttendanceRepositoryTests.cs.meta`
  - `?? Docs/features/attendance/issue-3.md`

## 자율 루프 결과

> 2026-12-08, /tdd-auto-loop로 진행. 위 「자율 루프 STOP」(Play 확인 실패 2개)은 이슈 2에서 남은 슬롯 연결을 채운 뒤 해소했다. 화면 연결과 Play 확인도 루프가 했고, 자동으로 확인하지 못한 것만 「사람이 확인할 것」에 남긴다.

| 단계 | 결과 | 비고 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 31개 (정상 11, 경계 7, 예외 13), 이미 동작 0개 |
| Red | OK | 구현 없음 31, 아직 안 함 0, 그 밖 0 |
| Green | OK | 1번째 시도, 테스트 127개 통과 |
| 화면 연결 | OK | Green의 `editor_tasks`는 없었다. 이슈 2에서 남은 슬롯 연결 27건 연결, 1건 건너뜀 |
| 완료 조건 검증 | OK | EditMode 5개 모두 충족 |
| Play 확인 | STOP 뒤 재시도 OK | 1차: 실패 2(연결 누락). 연결 뒤: 4개 중 통과 3, 확인 못 함 1 |
| Refactor | OK | 1건 중 1건 반영 |
| Play 재확인 | OK | 4개 중 통과 3, 확인 못 함 1 |

### 화면 연결

- [x] `Assets/02_Prefab/UI/UI_AttendancePopup.prefab` > Slot1~Slot7 > `UI_AttendanceSlot._highlight` ← `Highlight`
- [x] 같은 곳 `_readyBg` ← `Highlight/ReadyBg` (Slot1~Slot6)
- [x] 같은 곳 `_check` ← `Check`, `_doneCover` ← `Check/DoneCover` (Slot1~Slot7)
- 건너뜀: Slot7 `_readyBg` — Slot7에 `ReadyBg`가 없다. ADR-7대로 `null`로 둔다.
- `_claimButton`, `_messageText`, `_slots`는 사람이 먼저 연결했다. 사람이 바꾼 `GameScene.unity`(프리팹 인스턴스 정리)는 이슈 2 연결 커밋에 함께 넣었다.

### Play로 확인한 완료 조건

- [x] 1일차를 받은 뒤 Play를 멈췄다 다시 시작해 로그인하고 창을 열면 1일차에 체크가 있고 `ClaimButton`은 누를 수 없다.
  - 근거: Slot1 `Check`·`DoneCover` 켜짐, `ClaimButton.interactable=False`, `MessageText="내일 다시 와 주세요"`, 상태 `ClaimedToday` / 스크린샷 `Logs/tdd-auto-loop/attendance-issue-3/recheck-1.png`
- [x] 계정 A로 1일차를 받은 뒤 계정 B로 로그인해 창을 열면 B는 1일차를 받을 수 있다.
  - 근거: Slot1 `Highlight`·`ReadyBg` 켜짐, `ClaimButton.interactable=True`, `MessageText="오늘의 보상을 받으세요!"`, 상태 `Claimable` / 스크린샷 `Logs/tdd-auto-loop/attendance-issue-3/recheck-3.png`
- [x] 로그인하지 않고 GameScene을 바로 Play하면 경고가 남고 LoginScene이 열린다.
  - 근거: 경고 "로그인한 이메일이 없어 출석을 불러오지 못한다. LoginScene을 연다."(`AttendanceManager.cs:48`), 활성 씬 LoginScene / 스크린샷 `Logs/tdd-auto-loop/attendance-issue-3/recheck-4.png`

### 사람이 확인할 것

- [ ] Given 수령 직후일 때 / When 에디터를 강제로 종료하고 다시 열면 / Then 출석 기록이 남아 있다.
  - 확인 못 한 이유: 프로세스 강제 종료는 자동으로 재현할 수 없다. 수령 직후 PlayerPrefs의 `{이메일}_Attendance_ClaimedCount=1`, `{이메일}_Attendance_LastClaimDate='2026-12-08'`이 써진 것과, 일반 Play 종료 뒤에도 남는 것은 읽었다. 작업 관리자로 Unity를 종료하고 다시 열어 같은 계정으로 로그인한 출석 창에 1일차 체크가 남는지 본다.

### 검증이 남긴 것

- 경계 빈 곳(테스트 없음)
  - 키가 하나도 없을 때 경고가 남지 않음
  - 칸 수 8(위 끝+1)
  - 형식은 맞지만 없는 날짜(예: `2026-13-45`)
  - 칸 수 키는 없고 날짜 키만 있음
  - `PlayerPrefs.Save()`의 디스크 기록(EditMode로 확인 불가)
  - `AttendanceManager.Awake`의 로그인 확인과 `TryClaim` 저장(싱글톤이라 Play로 확인, 위에서 확인함)
- 더할 시나리오
  - [ ] [경계] `PlayerPrefsAttendanceRepository.Load` — 키가 하나도 없으면 경고 로그가 남지 않는다
  - [ ] [경계] `PlayerPrefsAttendanceRepository.Load` — 날짜 키가 `2026-13-45`이고 칸 수가 2이면 경고 로그가 한 번 남고 0칸, 날짜 없음이다
  - [ ] [예외] `PlayerPrefsAttendanceRepository.Load` — 칸 수 키는 없고 날짜 키가 `2026-12-08`이면 경고 로그가 한 번 남고 0칸, 날짜 없음이다
  - [ ] [경계] `PlayerPrefsAttendanceRepository.Load` — 저장된 칸 수가 8이고 날짜가 `2026-12-08`이면 경고 로그가 한 번 남고 0칸, 날짜 없음이다
- Refactor가 「이 스킬 밖」으로 남긴 것
  - 한 바퀴의 칸 수 7(`DayCount`)이 `Attendance`, `AttendanceRewardTableSO`, 저장소에 각각 `private const`로 3번 있다. 합치려면 public 멤버가 새로 생긴다.
  - `AttendanceManager`가 `AccountManager.Instance`를 직접 참조한다. `outgame.md`의 「Manager끼리 참조하지 않는다」와 어긋나지만 시그니처가 정한 방식이다.
  - `LoginSceneName` 상수가 `CurrencyManager`, `UpgradeManager`에도 따로 있다(이번 이슈 밖).
