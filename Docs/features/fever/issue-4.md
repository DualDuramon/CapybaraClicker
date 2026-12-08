# 이슈 4. 로그인 세션이 바뀌면 피버 초기화하기

> 기준 문서: [issues.md](issues.md), [prd.md](prd.md), [issue-3.md](issue-3.md)

## 시그니처

### 파일 자리

| 타입 | 구성 요소 | 파일 |
| --- | --- | --- |
| `FeverState` | 인게임 세션 초기화 | `Assets/01_Scripts/Ingame/Fever/FeverState.cs` |
| `FeverController` | 계정 이벤트와 HUD 연결 | `Assets/01_Scripts/Ingame/Fever/FeverController.cs` |
| `AccountManager` | 기존 계정 매니저의 로그인 상태 알림 | `Assets/01_Scripts/Outgame/Account/3.Manager/AccountManager.cs` |

### 선언

```csharp
// 충전량과 현재 피버를 같은 세션 초기화에서 비운다.
public sealed class FeverState : IReadOnlyFeverState
{
    public bool TryReset();
}
```

```csharp
// 같은 씬에 있는 동안 계정 변경을 구독해 피버를 초기화한다.
public sealed class FeverController : MonoBehaviour
{
    private AccountManager _accountManager;

    private void Start();
    private void OnDestroy();
    private void HandleAccountChanged();
}
```

```csharp
// 인증에 성공해 현재 계정이 달라지거나 로그아웃하면 알린다.
public class AccountManager : SingletonBehaviour<AccountManager>
{
    public event Action OnAccountChanged;

    public AuthResult LogIn(Account account);
    public AuthResult Register(Account account);
    public void LogOut();
}
```

계정 매니저는 기존 인증 결과를 유지하고, 성공한 로그인 또는 회원가입이 현재 이메일을 바꾸거나 로그아웃으로 이메일이 비워졌을 때 이벤트를 발행한다. `FeverController`는 `Start`에서 현재 매니저 인스턴스에 구독하고 `OnDestroy`에서 해제한다. 계정이 바뀌면 `TryReset`으로 충전량, 만료 시각, 남은 시간을 초기화하고 값이 바뀌었을 때 기존 HUD 갱신 이벤트를 발행한다. 앱의 백그라운드 시계 보정은 현재 앱 상태를 계속 따른다.

### 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `FeverState.TryReset` | 이미 충전 0회이고 피버가 비활성 | `false`를 반환하고 초기 상태를 유지한다. |
| `AccountManager.LogIn`, `Register` | 인증 실패 또는 계정이 유지됨 | 기존 결과를 반환한다. 계정 변경 이벤트는 발생하지 않는다. |
| `AccountManager.LogOut` | 로그인해 있지 않음 | 기존 인증 서비스 호출을 유지한다. 계정 변경 이벤트는 발생하지 않는다. |
| `FeverController.Start` | 구독할 계정 매니저가 없음 | 기존 씬의 인증 흐름을 따른다. 구독 및 해제할 인스턴스가 없다. |

계정 매니저와 컨트롤러의 구독은 Play로 확인한다. 현재 UI에 로그아웃 또는 계정 전환 버튼이 없으므로 같은 씬의 로그아웃과 계정 변경은 Play 중 디버거에서 기존 메서드를 호출한다.

## Play로 확인

- Given `Gauge/Percent`가 0%보다 큰 충전 상태, When 같은 씬에서 `AccountManager.LogOut()`을 호출한다, Then `Gauge/Fill`이 비고 `Gauge/Percent`가 `0%`가 되며 `Banner`는 숨겨져 있다.
- Given 피버가 활성화된 상태, When 같은 씬에서 `AccountManager.LogIn`으로 다른 계정 로그인에 성공한다, Then 다음 타격 전에 `Banner`가 숨겨지고 `Gauge/Fill`은 비며 `Gauge/Percent`는 `0%`가 된다.
- Given 피버가 활성화되었거나 충전량이 남아 있는 상태, When 앱을 완전히 종료하고 재실행한 뒤 로그인한다, Then `GameScene`의 `Gauge/Fill`은 비어 있고 `Gauge/Percent`는 `0%`이며 `Banner`는 숨겨져 있다.

## 테스트 시나리오

### 정상

- [ ] [정상] `FeverState.TryReset` — 직접 타격으로 29회 충전한 상태에서 초기화하면 `true`를 반환한다.
- [ ] [정상] `FeverState.ChargedHits` — 29회 충전 상태에서 초기화하면 0회가 된다.
- [ ] [정상] `FeverState.GaugeRatio` — 29회 충전 상태에서 초기화하면 비율은 0이다.
- [ ] [정상] `FeverState.IsActive` — 10초 피버 도중 6초가 남았을 때 초기화하면 피버가 비활성화된다.
- [ ] [정상] `FeverState.RemainingSeconds` — 10초 피버 도중 6초가 남았을 때 초기화하면 남은 시간이 0초다.
- [ ] [정상] `FeverState.ChargedHits` — 피버 중 초기화 직후 충전량은 0회다.
- [ ] [정상] `FeverState.TryApplyHit` — 피버를 초기화하고 다음 직접 타격을 처리하면 배율은 1이다.

### 경계

- [ ] [경계] `FeverState.TryReset` — 새 상태에서 초기화하면 `false`를 반환한다.
- [ ] [경계] `FeverState.TryReset` — 충전 상태를 초기화한 직후 다시 초기화하면 `false`를 반환한다.

### 예외

이미 초기화된 상태에서 `false`를 반환하는 경우는 경계 시나리오에 포함했다. 계정 인증 실패와 계정 이벤트는 Play에서 점검한다.

### EditMode 완료 조건 대조

| 완료 조건 (EditMode) | 맡는 시나리오 |
| --- | --- |
| 29회에서 초기화하면 0회와 비율 0 | 정상의 29회 초기화 반환값·충전량·비율 |
| 피버 상태에서 초기화하면 비활성·0초·0회, 다음 타격은 1배 | 정상의 피버 초기화 상태 및 `TryApplyHit` |
