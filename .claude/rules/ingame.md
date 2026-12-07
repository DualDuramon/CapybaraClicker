---
paths:
  - "Assets/01_Scripts/Ingame/**"
---

# 인게임 구조

클릭 한 번이 연출까지 가는 흐름이다. 재화와 업그레이드는 아웃게임 매니저의 것이라 `outgame.md`를 따른다.

```text
Clicker / AutoClicker → Capybara.Hit(ClickInfo) → CurrencyManager(골드) + FeedbackContainer.Play(ClickInfo) → IFeedback들
```

- `Clicker`(직접 클릭, `ClickType.Manual`)와 `AutoClicker`(오리의 자동 공격, `ClickType.Auto`)가 `ClickInfo`를 만들어 `Capybara.Hit`에 넘긴다. 대미지는 `UpgradeManager.ClickPower`와 `UpgradeManager.AutoPower`에서 읽는다. `ClickInfo`는 `Damage`, `HitPosition`, `ClickType`을 가진 읽기 전용 구조체(`Assets/01_Scripts/Ingame/Capybara/Click/ClickInfo.cs`)다.
- `Capybara.Hit`은 골드를 올리고(`CurrencyManager.TryAddCurrency(CurrencyType.Gold, ...)`), `FeedbackContainer.Play(info)`로 피격 연출을 재생한다. 연출이 필요한 값은 `ClickInfo`로만 전달한다.
- `FeedbackContainer`는 `Awake`에서 한 번 `GetComponentsInChildren<IFeedback>()`로 연출을 모아 두고 `Play` 때 차례로 재생한다. 그래서 연출 컴포넌트는 플레이 전에 컨테이너 오브젝트나 그 자식에 붙어 있어야 한다.

## 피드백

- 피드백은 `IFeedback.Play(ClickInfo)`를 구현한 `<이름>Feedback` 컴포넌트이고 `Assets/01_Scripts/Ingame/Feedbacks`에 둔다. 새로 만들 때는 `add-feedback` 스킬을 쓴다.
- `Play`는 연출만 한다. 골드 같은 게임 데이터를 바꾸지 않고, 다른 피드백·`Capybara`·`CurrencyManager` 같은 매니저를 참조하지 않는다.
- 현재 피드백: `ScaleFeedback`(움찔), `FlashFeedback`(번쩍임), `SoundFeedback`(효과음), `CameraShakeFeedback`(카메라 흔들기, 직접 클릭만), `DamageFloaterFeedback`(대미지 숫자), `AngerVfxFeedback`(확률로 분노 이펙트).

## 스폰되는 연출

- 새 오브젝트를 띄우는 연출은 피드백과 연출 프리팹으로 나눈다. 피드백은 판정(확률, 위치, offset)과 스폰만 하고, 연출 자체(커지기, 떠오르기, 흐려지기 등)는 프리팹의 스크립트가 맡는다.
  - `DamageFloaterFeedback` → `DamageFloater`(`Show(ClickInfo)`)
  - `AngerVfxFeedback` → `AngerVfx`(`Show()`). 띄울 위치는 피드백의 `_anchor` Transform으로 정하고, 재생 중이면 새로 띄우지 않는다.
- 스폰은 `ObjectSpawnManager.SpawnOrInstantiate(prefab, position, rotation, SpawnCategory)`로, 반환은 `ObjectSpawnManager.DespawnOrDestroy(gameObject)`로 한다. 매니저가 씬에 있으면 `SpawnCategory`(`Vfx`, `Floater`) 풀을 쓰고, 없으면 `Instantiate`와 `Destroy`로 대신한다. 풀 코드는 `Assets/01_Scripts/Core/ObjectPool`에 있다.
- 풀에서 재사용되는 연출 스크립트는 `ISpawnable`(`OnSpawned`, `OnDespawned`)을 구현한다. `Awake`와 `Start`는 한 번만 불리므로 스폰마다 초기화할 상태는 `Show`에서 잡고, `OnDespawned`에서 남은 트윈을 끊는다.
- 연출이 끝나면 스스로 `DespawnOrDestroy`를 부른다. 연출 트윈은 DOTween으로 쓰고, 재시작 전에는 이전 트윈을 끊고 기준값으로 되돌린다.
