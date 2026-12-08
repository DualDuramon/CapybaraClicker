---
name: tdd-red
description: issue-{N}.md의 승인된 시나리오를 실패하는 NUnit 테스트로 바꾸고, 컴파일용 stub을 만든다. 사용법 /tdd-red <이슈 번호>
disable-model-invocation: true
argument-hint: "[기능] <이슈 번호>"
---

# tdd-red

`/test-scenarios`에서 승인된 시나리오를 EditMode 테스트로 바꾸고, 모든 새 테스트가 **red**인 상태로 끝낸다. 이 스킬에서 red는 "구현이 없어서(`NotImplementedException`) 실패한다"는 뜻이다. 컴파일 오류나 테스트 준비 단계의 오류로 실패하는 것은 red가 아니다.

만드는 것은 테스트 파일과 stub뿐이다. 구현은 다음 단계의 몫이고, 씬·프리팹·에셋은 이 단계에서 다루지 않는다.

## 입력

`$ARGUMENTS`

- `1`: 이슈 번호. `docs/features/*/issue-1.md`가 하나뿐이면 그 기능으로 정한다. 여럿이면 어느 기능인지 묻는다.
- `attendance 1`: 기능 폴더 이름과 이슈 번호.
- `issue-{N}.md`가 없거나 `## 테스트 시나리오` 절이 비어 있으면 멈추고 `/test-scenarios {N}`을 먼저 하라고 알린다.

Git은 이 폴더를 `Docs/`(대문자)로 기록한다. 경로를 적을 때는 저장소에 있는 철자를 확인한다.

## 1. 읽기

- `issue-{N}.md`의 `## 시그니처`(파일 자리, 선언, 실패하는 경우)와 `## 테스트 시나리오`(테스트 파일 자리, 준비 방법, 시나리오)를 읽는다.
- 본보기 테스트 `Assets/01_Scripts/Tests/Editor/Upgrade/UpgradeTests.cs`를 읽는다. 이름, 주석, 준비 헬퍼의 모양을 맞춘다.
- 시그니처에 적힌 파일 가운데 이미 있는 파일을 읽는다. 앞 이슈에서 구현한 코드일 수 있다.

## 2. stub 만들기

시그니처의 **모든 타입**을 파일 자리에 만든다. 테스트하지 않는 매니저와 UI도 포함한다.

- 선언은 시그니처 그대로 쓴다. 클래스 종류, 상속, 어트리뷰트, 필드, `const`, 이름, 매개변수, 반환 타입이 모두 같아야 한다.
- 메서드, 생성자, 프로퍼티 getter의 본문에는 `throw new NotImplementedException();` 한 줄만 둔다. 필드를 그대로 돌려주는 프로퍼티(`=> _amount`)도 마찬가지다.
- `CLAUDE.md`의 코드 규칙을 따른다. 클래스 위 한 줄 주석은 시그니처의 주석을 옮긴다. 접근 제한자를 적고, 중괄호는 새 줄에서 연다.
- 파일이 이미 있으면 시그니처에 새로 생긴 멤버만 stub으로 더한다. 있는 구현은 그대로 둔다. 시그니처가 이미 구현된 멤버의 모양을 바꾼다면, 손대지 말고 멈춰서 묻는다.

완료 조건: `unity recompile --json --no-banner`이 컴파일 오류 없이 끝난다. 실패하면 오류를 고치고 다시 돌린다.

## 3. 시나리오를 테스트로 바꾸기

시나리오 한 줄이 테스트 메서드 하나다. 체크박스(`- [ ]`) 개수와 새 `[Test]` 개수가 같아야 한다.

- **자리**: issue-{N}.md에 적힌 테스트 폴더에 둔다. 파일은 대상 타입마다 하나(`{타입}Tests.cs`, 클래스도 같은 이름)다. 예: `AttendanceRewardTests.cs`, `AttendanceRewardTableSOTests.cs`.
- **이름**: 시나리오의 「조건이면 기대 동작이다」 부분을 밑줄로 이은 한국어 메서드 이름이다. `UpgradeTests`의 `레벨_0이면_비용은_기본_비용이다`와 같은 모양이다.
  - 띄어쓰기와 식별자에 쓸 수 없는 글자(`` ` `` `(` `)` `.` `,` `"`)는 밑줄로 바꾼다. 밑줄이 겹치면 하나로 줄인다.
  - 음수의 `-`는 `마이너스`로 쓴다(예: `양이_마이너스1이면`).
  - 한 클래스 안에서 이름이 겹치면, 다른 점(일차, 종류)을 이름에 더해 구분한다.
- **본문**: `// 준비:`, `// 실행:`, `// 확인:` 주석을 단계마다 한 줄씩 단다. 확인은 시나리오의 기대 동작 하나만 검사한다.
- **예외 시나리오**는 `Assert.Throws<정확한 예외 타입>`으로 쓴다. 정확한 타입이어야 stub의 `NotImplementedException`을 성공으로 잘못 받아들이지 않는다. 메시지 내용을 보는 시나리오는 `Throws`가 돌려준 예외의 `Message`를 검사한다.
- **준비 헬퍼**는 issue-{N}.md의 「준비 방법」을 따른다. 클래스 안 `private static` 메서드로 두고, 여러 테스트가 같이 쓰는 값(기획 테이블 등)만 헬퍼로 뺀다.
  - 준비 단계에서 stub을 부르면 안 된다. 그러면 실패 이유가 준비에서 난 `NotImplementedException`이 되어 시나리오를 확인하지 못한다. 준비는 직렬화나 리플렉션으로 필드를 채운다.
  - `JsonUtility`가 담지 못하는 값(NaN, 무한대)은 리플렉션으로 private 필드에 넣는다.
- `ScriptableObject.CreateInstance`로 만든 객체는 `[TearDown]`에서 `Object.DestroyImmediate`로 지운다.

## 4. 돌려서 red 확인

```sh
unity recompile --json --no-banner
unity command "test run" --mode editor --detach --json --no-banner   # jobId를 받는다
unity job wait <jobId> --json --no-banner                             # 끝날 때까지 기다린다
unity job status <jobId> --json --no-banner                           # 테스트별 결과
```

`unity command "test run"`을 바로(동기로) 돌리면 실패가 하나라도 있을 때 `data`가 `null`이고 실패한 이름 일부만 준다. 그래서 `--detach`로 돌리고 `job status`의 `data.result`에서 테스트마다 `fullName`, `status`, `message`를 본다.

- **새 테스트**가 `Failed`이고 `message`에 `NotImplementedException`이 있으면 red다. `Assert.Throws`가 다른 예외를 기대했는데 `NotImplementedException`이 났다는 메시지도 red다.
- 새 테스트가 다른 이유로 실패하면 테스트를 고친다. 다른 이유란 컴파일 오류, 준비 단계의 예외, 잘못된 기대값 등이다. stub에 구현을 넣어서 고치지 않는다.
- 새 테스트가 처음부터 `Passed`면 코드는 고치지 않는다. 그 테스트가 왜 통과하는지(이미 구현된 멤버를 부름, 검사가 비어 있음 등)를 찾아 보고에 적는다.
- **기존 테스트**는 모두 `Passed`여야 한다. 실패하면 새 stub이나 테스트가 기존 코드와 부딪혔는지 확인하고, 새로 만든 파일 쪽을 고친다.

완료 조건: 새 테스트가 모두 red이거나 처음부터 통과한 이유가 밝혀졌고, 기존 테스트가 모두 통과한다.

## 5. 보고

첫 줄은 아래 형식으로 쓴다.

> 새 테스트 {N}개 중 {N}개 실패, 기존 테스트 {N}개 통과

그 아래에 적을 것:

- 만든 stub 파일과 테스트 파일 경로
- 처음부터 통과한 새 테스트가 있으면 그 이름과 이유
- 고치는 동안 테스트를 바꾼 것이 있으면 무엇을 왜 바꿨는지

## Stop 훅과 겹칠 때

`.claude/hooks/domain-tests.sh`는 `4.Domain`에 커밋하지 않은 변경이 있으면 멈출 때 EditMode 테스트를 돌린다. red 상태에서는 이 훅이 "테스트가 실패했다"며 멈춤을 막는다.

- 훅이 알린 실패가 모두 4에서 확인한 새 테스트이고 `NotImplementedException` 때문이면 의도한 red다. 테스트와 stub을 그대로 두고, 의도한 red라고 한 줄 알린 뒤 끝낸다.
- 그 밖의 실패가 섞여 있으면 4로 돌아가 원인을 찾는다.
