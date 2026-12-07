---
paths:
  - "Assets/01_Scripts/Outgame/**/*.cs"
  - "Assets/01_Scripts/UI/**/*.cs"
---

# 아웃게임 구조

재화, 업그레이드, 계정, 출석처럼 플레이 장면 밖에서 쌓이고 저장되는 기능은 모두 이 구조를 따른다.

## 폴더

- 기능(도메인) 하나가 `Assets/01_Scripts/Outgame/<도메인>` 폴더 하나다. 그 안에 `2.UseCase`, `3.Manager`, `4.Domain`, `5.Repository`를 두고, 필요 없는 계층 폴더는 만들지 않는다.
- 1계층(Presentation)은 `Assets/01_Scripts/UI/<도메인>`에 둔다. 도메인 폴더 안에 두지 않는다.
- 인게임 장면의 코드는 `Assets/01_Scripts/Ingame`이며 이 구조에 속하지 않는다(`ingame.md`).

## 계층

- **1.Presentation(UI)**: 화면을 그리고 버튼 입력을 받는다. 매니저 이벤트를 `Start`에서 구독하고 `OnDestroy`에서 해제하며, 이벤트가 올 때만 Refresh한다. 규칙을 판단하거나 데이터를 직접 바꾸지 않는다.
- **2.UseCase**: 여러 도메인이 협력하는 시나리오 하나(예: 재화를 내고 업그레이드를 산다)를 맡는다. 시나리오가 한 도메인 안에서 끝나면 만들지 않는다.
- **3.Manager**: 한 도메인의 현재 상태를 들고 읽기·쓰기를 열어 준다. 바뀌면 저장하고 이벤트로 알린다.
- **4.Domain**: 도메인의 값 객체, 엔티티, 종류 enum, 기획 값, 저장소 인터페이스를 둔다. 도메인 규칙은 모두 여기에 있다.
- **5.Repository**: 저장소 인터페이스의 구현체다. 저장 방식(PlayerPrefs, 게임 서버 등)만 안다.

## 참조 방향

UI → UseCase → Manager → Domain ← Repository. 위쪽만 아래쪽을 알고, 아래쪽은 위쪽을 모른다.

- 예외 1: UI는 읽기만 하거나 한 도메인만 다룰 때 UseCase를 건너뛰고 Manager를 직접 부른다.
- 예외 2: Manager는 어떤 구현체를 쓸지 정하려고 `Awake`에서 5.Repository의 구현체를 한 번 만든다. 그 뒤에는 Domain의 인터페이스로만 쓴다.
- 예외 3: Manager가 UI에 알리는 길은 `event Action` 하나뿐이다. UI 타입은 참조하지 않는다.
- 예외 4: 인게임 코드(UI가 아닌 `Ingame`)는 UseCase를 건너뛰고 Manager를 직접 부른다.
- Manager끼리는 서로 참조하지 않는다. 도메인을 가로지르는 일은 UseCase가 맡는다.

## 구성 요소

- **값 객체**(4.Domain): 불변 `readonly struct`다. 종류와 금액처럼 값 전체로 같음을 비교하고, 생성자에서 잘못된 값을 막아 만들어진 값은 언제나 유효하다. 연산은 새 값을 돌려준다.
- **엔티티**(4.Domain): 식별자(종류)가 같으면 같은 객체이고, 상태는 setter 없이 메서드로만 바꾼다. 생성자에서 불변식을 검사하고 다른 도메인과 매니저를 참조하지 않는다. 밖에는 읽기 전용 인터페이스로 내보낸다.
- **기획 값**(4.Domain): Inspector에서 넣는 `[Serializable]` 클래스와 ScriptableObject다. 코드는 읽기만 하며 플레이 중 바뀌는 값은 담지 않는다.
- **저장소**: 인터페이스는 4.Domain, 구현체는 5.Repository다. `Save`와 `Load`만 하고 규칙은 판단하지 않는다. 저장된 값이 깨졌으면 경고를 남기고 유효한 값으로 고쳐 돌려준다.
- **유스케이스**(2.UseCase): `MonoBehaviour`가 아닌 일반 클래스이고 상태를 들지 않는다. 실행해도 되는지 묻는 `CanExecute`와 실제로 하는 `Execute`를 나눈다. 실패하면 아무것도 바꾸지 않고 `false`를 돌려준다.
- **매니저**(3.Manager): `SingletonBehaviour<T>`를 상속한다. 상태는 `Awake`에서 저장소로 불러와 UI의 `Start`보다 먼저 준비한다. 바꾸는 메서드는 `Try...`로 이름 짓고, 바뀐 것이 없으면 저장도 알림도 하지 않는다. 이벤트에는 읽기 전용 인터페이스를 실어 보낸다.

## 새 기능을 추가할 때

- 도메인 폴더를 만들고 Domain(값·엔티티·저장소 인터페이스) → Repository → Manager → UseCase → UI 순서로 아래쪽부터 쌓는다.
- 매니저는 같은 방식으로 `OnXxxChanged` 이벤트를 하나 가진다. UI는 그 이벤트만 구독한다.
