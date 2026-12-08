---
name: tdd-green
description: tdd-red로 만든 stub을 구현해 issue-{N}.md의 테스트를 모두 통과시킨다. 사용법 /tdd-green <이슈 번호>
disable-model-invocation: true
argument-hint: "[기능] <이슈 번호>"
---

# tdd-green

`/tdd-red`가 만든 stub을 구현해서 새 테스트를 모두 **green**으로 만든다. green은 새 테스트와 기존 테스트가 모두 통과하고, 이 이슈의 시그니처에 `NotImplementedException`이 하나도 남지 않은 상태다.

테스트는 명세다. 이 단계에서 바꾸는 것은 구현 코드뿐이다. 테스트와 기대가 맞지 않으면 구현을 테스트에 맞추고, 테스트가 틀렸다고 보이면 멈춰서 묻는다.

## 입력

`$ARGUMENTS`

- `1`: 이슈 번호. `docs/features/*/issue-1.md`가 하나뿐이면 그 기능으로 정한다. 여럿이면 어느 기능인지 묻는다.
- `attendance 1`: 기능 폴더 이름과 이슈 번호.
- `issue-{N}.md`가 없거나, 시그니처의 파일에 stub이 없으면 멈추고 `/tdd-red {N}`을 먼저 하라고 알린다.

Git은 이 폴더를 `Docs/`(대문자)로 기록한다. 경로를 적을 때는 저장소에 있는 철자를 확인한다.

## 1. 읽기

- `issue-{N}.md` 전체를 읽는다. 시그니처, 실패하는 경우, PRD와 다르게 정한 것, Play로 확인, 테스트 시나리오가 들어 있다.
- `issues.md`에서 이 이슈의 설명을 읽는다. 매니저와 UI가 할 일이 여기에 있다.
- `prd.md`의 ADR 가운데 이 이슈가 만드는 타입에 관한 것을 읽는다.
- `.claude/rules/outgame.md`, 그리고 `CLAUDE.md`의 코드 규칙과 UI 규칙을 읽는다.
- 이 이슈의 stub 파일과 테스트 파일을 모두 읽는다.
- 본보기 구현을 읽는다.
  - `Outgame/Upgrade/4.Domain/Upgrade.cs`: 검사와 예외 메시지
  - `Outgame/Upgrade/3.Manager/UpgradeManager.cs`: 매니저 `Awake`의 중복 인스턴스 처리, 테이블 검사
  - `UI/Upgrade/UI_UpgradeItem.cs`: UI의 `Start` 구독과 `OnDestroy` 해제
- 이슈가 쓰는 에셋(`Assets/07_Data`의 테이블 등)이 있는지 확인하고, 있으면 값을 읽는다. 없으면 보고에 적는다. 에셋은 이 단계에서 만들지 않는다.

## 2. 기준 상태

구현하기 전에 테스트를 한 번 돌려(4의 명령) 기준을 적어 둔다.

- 새 테스트는 모두 `NotImplementedException`으로 실패해야 한다.
- 기존 테스트는 모두 통과해야 한다.

이와 다르면, 예를 들어 이미 통과하는 새 테스트나 실패하는 기존 테스트가 있으면, 멈추고 알린다.

## 3. 구현

stub의 `throw new NotImplementedException();`을 구현으로 바꾼다. 순서는 아웃게임 구조의 아래쪽부터다: 4.Domain → 5.Repository → 3.Manager → 2.UseCase → UI.

- **테스트가 있는 타입**(대개 4.Domain): 테스트를 통과시키는 가장 단순한 구현을 쓴다. 검사와 예외는 issue-{N}.md의 「실패하는 경우」 표대로 한다. 예외 타입과 메시지에 넣을 값(일차, 종류, 양)도 표를 따른다.
- **테스트가 없는 타입**(매니저, UI): issues.md의 설명, ADR, 「Play로 확인」 항목을 만족하게 구현한다. 매니저와 UI는 본보기 코드와 같은 모양으로 쓴다.
- 시그니처는 그대로 둔다. 이름, 매개변수, 반환 타입, 필드를 바꾸지 않는다. 바꿔야만 구현할 수 있으면 멈추고 묻는다.
- 시그니처에 없는 public 멤버를 더하지 않는다. 클래스 안 private 헬퍼는 `CLAUDE.md`의 함수 분리 규칙 안에서 쓸 수 있다.
- `CLAUDE.md` 코드 규칙을 지킨다. 특히 클래스 위 한 줄 주석, 메서드 안 단계마다 한 줄 한국어 주석, `[SerializeField] private _camelCase`가 중요하다.
- 구현이 시나리오와 맞지 않아 테스트를 바꾸고 싶어지면 바꾸지 않는다. 멈추고 어느 테스트가 왜 맞지 않는지 묻는다.

완료 조건: 시그니처의 모든 파일에서 `NotImplementedException`을 찾으면(`grep`) 하나도 나오지 않는다.

## 4. 돌려서 green 확인

```sh
unity recompile --json --no-banner
unity command "test run" --mode editor --detach --json --no-banner   # jobId를 받는다
unity job wait <jobId> --json --no-banner                             # 끝날 때까지 기다린다
unity job status <jobId> --json --no-banner                           # 테스트별 결과
```

`unity command "test run"`을 동기로 돌리면 실패가 하나라도 있을 때 `data`가 `null`이다. 그래서 `--detach`로 돌리고, `job status`의 `data.result`에서 테스트마다 `fullName`, `status`, `message`를 본다.

- 실패한 테스트가 있으면 `message`를 읽고 구현을 고친 뒤 다시 돌린다.
- 기존 테스트가 실패하면 새 구현이 기존 코드와 부딪힌 것이다. 새 구현 쪽을 고친다.

이어서 코드 스타일 검사를 돌린다. 경고가 나오면 고친다.

```sh
dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn
```

완료 조건: 컴파일 오류 0, 테스트 전체 `Passed`, 스타일 검사 통과.

## 5. issue-{N}.md 체크

`## 테스트 시나리오`에서 통과한 시나리오의 `- [ ]`를 `- [x]`로 바꾼다. 다른 내용은 고치지 않는다.

## 6. 보고

첫 줄은 아래 형식으로 쓴다.

> 새 테스트 {N}개 중 {N}개 통과, 기존 테스트 {N}개 통과

그 아래에 적을 것:

- 구현한 파일 목록
- **Editor에서 할 일**: 이 이슈의 Play 확인에 필요하지만 코드로 하지 않은 연결이다.
  - 어느 오브젝트에 어떤 컴포넌트를 붙이는지
  - 어떤 필드에 무엇을 연결하는지
  - 필요한데 없는 에셋
  - 씬·프리팹 수정은 Unity Editor에서 사람이 하므로, 빠짐없이 목록으로 적는다.
- **Play로 확인**: issue-{N}.md의 「Play로 확인」 항목을 그대로 체크리스트로 옮긴다.
- 구현하면서 시그니처, ADR과 다르게 판단한 것이 있으면 그 내용과 이유
