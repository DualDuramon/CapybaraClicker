# 이슈 3. 앱 복귀 후 남은 피버 이어가기

> 기준 문서: [issues.md](issues.md), [prd.md](prd.md), [issue-2.md](issue-2.md)

## 시그니처

### 파일 자리

| 타입 | 구성 요소 | 파일 |
| --- | --- | --- |
| `FeverClock` | 백그라운드 시간을 제외하는 인게임 시계 | `Assets/01_Scripts/Ingame/Fever/FeverClock.cs` |
| `FeverController` | Unity 앱 상태 감지 | `Assets/01_Scripts/Ingame/Fever/FeverController.cs` |

### 선언

```csharp
// 단조 증가 시각에서 백그라운드 구간을 제외한다.
public sealed class FeverClock
{
    private double _pausedSeconds;
    private double? _pausedAtSeconds;

    public double GetPlayTimeSeconds(double monotonicSeconds);
    public bool TrySetPaused(bool isPaused, double monotonicSeconds);
}
```

```csharp
// 앱 일시정지 콜백을 타격과 HUD가 공유하는 시계에 연결한다.
public sealed class FeverController : MonoBehaviour
{
    private readonly FeverClock _clock;
    private double GetPlayTimeSeconds();
    private void OnApplicationPause(bool isPaused);
}
```

이슈 2의 단조 증가 시계가 원시 시각을 읽는다. `FeverClock`은 백그라운드에 들어갈 때 해당 시각을 기억하고, 복귀 때 일시정지 구간을 누적한다. `FeverController`는 상태 갱신과 타격 모두에 보정된 시각을 전달한다. Unity 콜백과 HUD는 기존 연결을 이용해 Play로 확인한다.

### 실패하는 경우

| 대상 | 조건 | 결과 |
| --- | --- | --- |
| `FeverClock.GetPlayTimeSeconds`, `TrySetPaused` | 원시 시각이 음수 또는 비유한 값 | `ArgumentOutOfRangeException` |
| `FeverClock.TrySetPaused` | 현재와 같은 일시정지 상태를 다시 받음 | `false`. 기존 일시정지 시작점과 누적 시간은 유지한다. |

## Play로 확인

- Given 피버 진행 중 `Gauge/Percent`가 0%보다 큰 상태, When 앱을 백그라운드에 10초 넘게 둔 뒤 복귀한다, Then `Banner`가 표시되고 `Gauge/Fill`은 전환 직전 수준에서 감소를 이어 간다.
- Given 백그라운드에서 돌아왔고 피버 시간이 남은 상태, When 복귀 직후 직접 타격한 뒤 남은 시간이 다 지나도록 기다린다, Then 타격은 2배로 처리되고 시간이 만료되면 `Banner`가 숨겨지고 `Gauge/Percent`가 `0%`가 된다.
- Given 피버 진행 중 기기 날짜를 조정할 수 있는 상태, When 기기 날짜를 바꾼 뒤 복귀한다, Then `Gauge/Fill`은 백그라운드 직전에 남은 수준에서 감소를 이어 간다.

## 테스트 시나리오

### 정상

- [x] [정상] `FeverClock.GetPlayTimeSeconds` — 플레이 시작 후 일시정지가 없고 원시 시각이 104초이면 플레이 시각은 104초다.
- [x] [정상] `FeverClock.TrySetPaused` — 104초에 백그라운드로 들어가면 `true`를 반환한다.
- [x] [정상] `FeverClock.GetPlayTimeSeconds` — 104초에 백그라운드로 들어가고 원시 시각이 114초이면 플레이 시각은 104초로 유지된다.
- [x] [정상] `FeverClock.TrySetPaused` — 104초에 멈춘 뒤 124초에 복귀하면 `true`를 반환한다.
- [x] [정상] `FeverClock.GetPlayTimeSeconds` — 104초에 멈추고 124초에 복귀하면 플레이 시각은 104초다.
- [x] [정상] `FeverState.RemainingSeconds` — 100초에 피버를 발동하고 104~124초의 백그라운드 시간을 제외하면 복귀 직후 6초가 남는다.
- [x] [정상] `FeverState.GaugeRatio` — 100초에 피버를 발동하고 104~124초의 백그라운드 시간을 제외하면 복귀 직후 비율은 0.6이다.

### 경계

- [x] [경계] `FeverState.IsActive` — 104~124초에 백그라운드에 있었고 복귀 후 6초가 지나 원시 시각이 130초가 되면, 100초에 발동한 피버는 종료 상태다.
- [x] [경계] `FeverState.GaugeRatio` — 104~124초에 백그라운드에 있었고 복귀 후 6초가 지나면 게이지 비율은 0이다.
- [x] [경계] `FeverClock.GetPlayTimeSeconds` — 104~124초와 126~129초에 백그라운드에 있었다면 원시 시각 130초에서 플레이 시각은 107초다.

### 예외

- [x] [예외] `FeverClock.GetPlayTimeSeconds` — −1이나 `double.NaN`을 넘기면 각 입력에 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `FeverClock.TrySetPaused` — −1이나 `double.PositiveInfinity`를 넘기면 각 입력에 `ArgumentOutOfRangeException`을 던진다.
- [x] [예외] `FeverClock.TrySetPaused` — 104초에 이미 멈춘 상태에서 110초에 중복 일시정지 신호가 들어오면 `false`이고 시작점은 104초다.
- [x] [예외] `FeverClock.TrySetPaused` — 124초에 복귀한 상태에서 126초에 중복 복귀 신호가 들어오면 `false`이고 총 제외 시간은 20초다.

### EditMode 완료 조건 대조

| 완료 조건 (EditMode) | 맡는 시나리오 |
| --- | --- |
| 4초 경과 후 20초 백그라운드, 복귀 시 6초와 60% | 정상의 104초 정지·124초 복귀 및 `RemainingSeconds`, `GaugeRatio` |
| 복귀 후 6초가 지나면 종료 및 게이지 0 | 경계의 원시 시각 130초에 피버 종료·비율 0 |

## 자율 루프 결과

> 2026-12-09, 기존 작업 트리를 보존하며 진행. 실제 일시정지와 복귀를 연속 호출하는 통합 테스트를 추가했다.

| 단계 | 결과 | 비고 |
| --- | --- | --- |
| 시나리오 | OK | 14개, EditMode 조건 2개 대응 |
| Red | OK | 신규 14개 구현 없음, 기존 218개 통과 |
| Green | OK | 컴파일 오류 0, 테스트 232개와 lint 통과 |
| 화면 연결 | 건너뜀 | 기존 컨트롤러 연결 재사용 |
| 완료 조건 검증 | OK | 통합 테스트 보완 후 EditMode 2/2, 전체 233개 통과 |
| Play 확인 | OK | 실기기 미연결로 3개 확인 못 함 |
| Refactor | OK | 반영 0개, 테스트 233개와 lint 통과 |
| Play 재확인 | 건너뜀 | 반영된 리팩터 없음 |

### 화면 연결

- 기존 연결 재사용, 추가 작업 없음.

### Play로 확인한 완료 조건

- 없음. 실기기가 연결되지 않아 실제 앱 상태 전환을 확인하지 못했다.

### 사람이 확인할 것

- [ ] 피버 중 앱을 10초 넘게 백그라운드에 둔 뒤 복귀해 배너와 게이지가 직전 수준에서 이어지는지 확인.
- [ ] 복귀 직후 직접 타격의 2배 대미지와 남은 시간 만료 후 배너 숨김 및 0% 확인.
- [ ] 피버 중 백그라운드에서 기기 날짜를 변경한 뒤 복귀해 게이지가 직전 수준에서 이어지는지 확인.
  - 확인 못 한 이유: 실제 앱 전환과 날짜 변경을 검증할 실기기가 연결되지 않았다.

### 검증이 남긴 것

- 경계 빈 곳: 없음.
- 더할 시나리오: 없음.
