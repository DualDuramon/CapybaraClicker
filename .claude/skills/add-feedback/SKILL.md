---
name: add-feedback
description: IFeedback을 구현하는 새 피드백(연출) 컴포넌트를 하나 추가한다. "피드백 추가", "타격 시 화면 흔들기", "대미지 숫자 띄우기"처럼 클릭·타격 때 재생할 새 연출을 만들어 달라는 요청에 쓴다.
---

# add-feedback

`IFeedback`을 구현하는 `<이름>Feedback.cs` 스크립트를 **하나** 만든다. 씬·프리팹과 다른 스크립트는 건드리지 않는다.

## 먼저 읽을 것

아래를 읽고 현재 코드를 기준으로 삼는다. 이 문서와 코드가 다르면 코드를 따른다.

- `CLAUDE.md`: 코드 규칙, 파일 자리, 주석 규칙
- `Assets/01_Scripts/Ingame/Feedbacks/IFeedback.cs`: 구현할 메서드 (현재 `void Play(ClickInfo info)`)
- `Assets/01_Scripts/Ingame/Feedbacks/FeedbackContainer.cs`: 피드백을 모아 재생하는 방식
- `Assets/01_Scripts/Ingame/Capybara/Click/ClickInfo.cs`: `Play`가 받는 값 (`Damage`, `HitPosition`, `ClickType`)
- 같은 폴더의 기존 `*Feedback.cs`: 이름, 주석, 필드 배치의 본보기

폴더 이름은 `01_Scripts`(복수)와 `Feedbacks`(복수)다. 철자를 확인한다.

## 작업 순서

1. **요구 파악.** `Play`가 받는 `ClickInfo`의 어느 값을 쓸지, 새 연출에 필요한 참조(Transform, Renderer, 프리팹, AudioSource 등)와 조절값(시간, 세기, 색 등)을 정리한다.
2. **바꿔야 하는지 확인.** 연출을 넣으려면 `Capybara`, `FeedbackContainer`, `IFeedback`, `GameManager`나 기존 피드백을 바꿔야 한다면 **파일을 만들기 전에 멈추고** 무엇을 왜 바꿔야 하는지 알린다. 예: `ClickInfo`에 없는 값이 필요하다, 기존 피드백과 같은 대상을 함께 움직여야 한다. 사용자 답을 받기 전에는 진행하지 않는다.
3. **파일 생성.** `Assets/01_Scripts/Ingame/Feedbacks/<이름>Feedback.cs` 하나만 만든다. 클래스 이름은 파일 이름과 같고 `MonoBehaviour, IFeedback`을 상속·구현한다. `.meta`는 Unity가 만든다.
4. **검사.**
   - `dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn`을 돌린다. 경고가 나오면 새 파일만 고친다.
   - Unity가 연결돼 있으면(Unity MCP·CLI) 재컴파일하고 Console에 컴파일 오류가 없는지 확인한다. 연결이 없으면 **컴파일 미확인**이라고 보고한다.

## 구현 규칙

- `Play`는 연출만 한다. 골드나 게임 데이터를 바꾸지 않는다. 다른 피드백, `Capybara`, `GameManager`를 참조하지 않는다. 필요한 값은 `ClickInfo`로만 받는다.
- 조절값은 기본값을 둔 `[SerializeField] private` 필드로 둔다. 고정된 참조는 `Awake`에서 한 번 찾아 둔다(`GetComponent`, `Camera.main` 등). `Awake`에는 `private`을 적는다.
- 같은 대상에 Tween을 다시 시작할 때는 먼저 이전 Tween을 끊고(`DOKill`), `Awake`에서 기억해 둔 기준값(원래 크기, 색, 위치 등)으로 되돌린 뒤 시작한다.
- 필수 참조가 비어 있으면 조용히 건너뛰지 않는다. `Awake`에서 `Debug.LogError`로 어느 칸이 비었는지 `this`와 함께 알리고, `Play`는 비어 있는 채로 진행하지 않고 빠져나온다.
- 새 오브젝트를 띄우는 연출(예: 대미지 숫자)은 프리팹을 `[SerializeField]`로 받아 `ObjectSpawnManager.SpawnOrInstantiate`로 꺼낸다(매니저가 없으면 `Instantiate`로 대신한다). 풀링 규칙은 `.claude/rules/ingame.md`를 따르고 새 풀링 코드는 만들지 않는다. UI는 코드로 새로 만들지 않는다.
- 스타일은 CLAUDE.md를 따른다: 클래스 위에 한국어 한 줄 주석, 메서드 안에는 단계마다 한 줄 주석, private 필드 `_camelCase`, 중괄호는 새 줄, 공백 4칸.
- 씬과 프리팹은 건드리지 않는다. 컴포넌트를 붙이고 칸을 연결하는 일은 사용자가 Unity Editor에서 한다.

## 보고할 것

- 새 파일 경로, 기존 파일을 바꿨는지 여부(바꿨다면 멈추고 물어봤어야 하므로 보통 "없음")
- 서식 검사 결과와 Console 확인 여부(미확인이면 "컴파일 미확인")
- 사용자가 Editor에서 할 일:
  - **붙일 오브젝트**: `FeedbackContainer`가 있는 오브젝트나 그 자식. 컨테이너는 `Awake`에서 한 번 `GetComponentsInChildren<IFeedback>()`로 모으므로, 플레이 전에 붙어 있어야 한다.
  - **연결할 칸**: 필수 참조 필드와 기본값이 있는 조절값
  - **Play에서 볼 동작**: 클릭했을 때 무엇이 어떻게 보이는지
