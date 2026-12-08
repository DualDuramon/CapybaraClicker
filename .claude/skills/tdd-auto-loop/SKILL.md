---
name: tdd-auto-loop
description: 이슈를 받아 시나리오 → Red → Green → 화면 연결·완료 조건 검증·Play 확인 → Refactor·Play 재확인 → 커밋을 사람에게 묻지 않고 끝까지 돌린다. 단계마다 서브에이전트를 띄우고, 자동으로 확인하지 못한 것만 사람에게 목록으로 남긴다. 사용법 /tdd-auto-loop <이슈 번호 | 범위 2-5>
disable-model-invocation: true
argument-hint: "[기능] <이슈 번호 | 시작-끝>"
---

# tdd-auto-loop

이슈 하나를 TDD 이슈 사이클 순서로 **사람의 동의 없이** 끝까지 진행한다. 씬·프리팹 연결과 Play 확인도 서브에이전트가 `unity-editor-mcp`로 직접 한다. 자동으로 확인할 수 없는 것만 끝날 때 사람이 볼 목록으로 남긴다.

진행 순서는 아래로 정한다. 다른 문서에 다른 순서가 있어도 이 스킬에서는 이 순서를 따른다.

| # | 단계 | 실행 | 따를 문서 |
| --- | --- | --- | --- |
| 0 | 사전 점검 | 이 세션 | 이 문서 「0. 사전 점검」 |
| 1 | 시나리오 | `general-purpose` 서브에이전트 | `.claude/skills/test-scenarios/SKILL.md` |
| 2 | Red | `general-purpose` 서브에이전트 | `.claude/skills/tdd-red/SKILL.md` |
| 3 | Green | `general-purpose` 서브에이전트 (최대 3번) | `.claude/skills/tdd-green/SKILL.md` |
| 4-1 | 화면 연결 | `general-purpose` 서브에이전트 | 이 문서 「4-1. 화면 연결」 |
| 4-2 | 완료 조건 검증 | `ac-verifier` 서브에이전트 | `.claude/agents/ac-verifier.md` |
| 4-3 | Play 확인 | `general-purpose` 서브에이전트 | 이 문서 「Play 확인 공통 규칙」 |
| 5-1 | Refactor | `general-purpose` 서브에이전트 | `.claude/skills/tdd-refactor/SKILL.md` |
| 5-2 | Play 재확인 | `general-purpose` 서브에이전트 | 이 문서 「Play 확인 공통 규칙」 |
| 6 | 이슈 기록 | 이 세션 | 이 문서 「6. 이슈 기록」 |
| 7 | 커밋 | `general-purpose` 서브에이전트 | 이 문서 「7. 커밋」 |

## 입력

`$ARGUMENTS`

- `2`: 이슈 하나. `Docs/features/*/issues.md`가 하나뿐이면 그 기능으로 정한다. 여럿이면 STOP이다(어느 기능인지 추측하지 않는다).
- `attendance 2`: 기능 폴더 이름과 이슈 번호.
- `2-5`, `attendance 2-5`: 2, 3, 4, 5를 **차례로 한 이슈씩** 돌린다. 한 이슈가 STOP이면 뒤 이슈는 시작하지 않고 거기서 끝낸다.
- 번호가 없거나 읽을 수 없는 모양이면 STOP이다.

Git은 문서 폴더를 `Docs/`(대문자)로 기록한다. 경로를 적을 때는 저장소의 철자를 쓴다.

## 이 세션이 지킬 것

- **묻지 않는다.** `AskUserQuestion`을 쓰지 않고, 승인을 기다리며 턴을 끝내지 않는다.
- **코드 본문을 보지 않는다.** `Assets/**/*.cs`를 Read·Grep·`cat`·`git diff`(내용)로 열지 않는다. 코드는 서브에이전트만 본다. 이 세션이 쓰는 것은 아래뿐이다.
  - 문서 읽기와 쓰기: `issues.md`, `issue-{N}.md`
  - 이름만 나오는 git 명령: `git status --porcelain`, `git diff --name-only`, `git log -1 --name-only`
  - 서브에이전트가 돌려준 JSON
- **Unity Editor를 직접 만지지 않는다.** `unity-editor-mcp` 도구는 서브에이전트만 쓴다.
- **단계마다 서브에이전트 하나.** `Agent` 도구(예전 이름 Task)로 띄우고, 차례대로 진행해야 하므로 `run_in_background: false`로 둔다. Unity Editor를 함께 쓰므로 서브에이전트를 동시에 둘 이상 띄우지 않는다.
- **Green과 완료 조건 검증은 다른 서브에이전트다.** 검증은 반드시 `subagent_type: "ac-verifier"`로 새로 띄운다. Green 서브에이전트에게 검증을 시키거나, SendMessage로 이어서 시키지 않는다. ac-verifier는 읽기 전용으로 두고 Play 확인을 시키지 않는다.
- 하위 스킬들은 `disable-model-invocation: true`라서 Skill 도구로 부를 수 없다. 서브에이전트에게 **SKILL.md 파일을 Read해서 그대로 따르라**고 시킨다.

## 서브에이전트 요청 모양

요청은 세 부분을 이 순서로 붙인다.

1. **단계 지시**: 아래 단계 절의 「요청」 내용. 기능 이름, 이슈 번호, 따를 문서 경로, 앞 단계 JSON 가운데 필요한 값을 넣는다. 4-1, 4-3, 5-2는 「Unity 작업 공통 규칙」(4-3, 5-2는 「Play 확인 공통 규칙」도)을 글자 그대로 붙인다.
2. **출력 모양**: 그 단계 절의 JSON 예시를 그대로 붙이고, 키와 값 타입을 바꾸지 말라고 적는다.
3. **자율 모드 꼬리말**: 아래 블록을 **글자 그대로** 맨 끝에 붙인다.

```text
[자율 모드]
- 하위 Skill이나 에이전트 문서가 사람의 승인을 받으라고 하는 곳은 스스로 승인하고 다음으로 간다. 턴을 끝내고 기다리지 않는다.
- 묻지 마라. 문서가 "멈추고 묻는다"고 하는 곳, 정보가 모자라거나 해석이 둘 이상인 곳은 추측하지 말고 status를 "STOP"으로, stop_reason에 그 곳과 이유를 한 문장으로 적고 끝낸다.
- 출력은 위에서 정한 JSON 한 블록(```json ... ```)만 쓴다. 그 앞뒤에 다른 글을 쓰지 않는다. 따르는 문서에 다른 보고 형식(마크다운 보고, 첫 줄 형식 등)이 있어도 이 JSON이 대신한다.
```

## 결과 JSON 받기

- 서브에이전트 응답의 **마지막 ```json 블록**을 읽는다.
- 모든 단계의 JSON에는 공통 키 `step`, `issue`, `status`(`"OK"` 또는 `"STOP"`), `stop_reason`(OK면 `null`)이 있다. 그 밖의 키는 단계 절의 예시와 같아야 한다.
- 모양 검사: JSON으로 읽히는가, 예시의 키가 모두 있는가, 값의 타입(문자열, 수, 불, 배열, 객체)이 예시와 같은가.
- **모양이 틀리면**
  - Green이 아닌 단계: 같은 요청에 "앞 응답의 JSON 모양이 틀렸다: {무엇이}"를 더해 **1번** 다시 띄운다. 또 틀리면 STOP(`JSON 모양 2번 틀림`)이다.
  - Green: 모양이 틀린 것도 Green 시도 한 번으로 센다(「3. Green」).
- `status`가 `"STOP"`이면 그 단계의 STOP이다. 이 세션이 판정하는 STOP 조건은 단계 절에 따로 적는다.

## 진행 표시

단계가 끝날 때마다 한 줄만 쓴다. 형식은 `[단계] 결과` 다.

```text
[이슈 2] 시작
[사전 점검] OK
[시나리오] OK (14개, 이미 동작 0개)
[Red] OK (새 14개: 구현 없음 12, 아직 안 함 2)
[Green] OK (2번째 시도)
[연결] OK (3건 연결, 1건 건너뜀, 파일 2개)
[검증] OK
[Play] OK (4개 중 통과 3, 확인 못 함 1)
[Refactor] OK (3건 중 2건 반영)
[Play 재확인] OK (6개 중 통과 5, 확인 못 함 1)
[기록] OK
[커밋] OK (a1b2c3d)
```

STOP이면 `[Green] STOP(3번 실패)`, `[Red] STOP(그 밖 2개)`, `[Play] STOP(실패 1개)`, `[시나리오] STOP(JSON 모양 2번 틀림)`처럼 괄호에 이유를 짧게 쓴다. 건너뛴 단계는 `[Red] 건너뜀(EditMode 완료 조건 없음)`처럼 쓴다.

## STOP 처리

어느 단계에서든 STOP이면 아래를 하고 **그 이슈와 남은 범위를 끝낸다**. 사람에게 묻지 않는다.

1. `issue-{N}.md` 맨 끝에 아래 절을 덧붙인다. 파일이 없으면 `# 이슈 {N}. {issues.md의 제목}` 한 줄로 만들고 붙인다. 단, 이슈가 issues.md에 없어서 멈춘 경우에는 파일을 만들지 않는다.

   ```markdown
   ## 자율 루프 STOP

   - 일시: 2026-12-08
   - 단계: Play 확인
   - 이유: 실패 1개. `ClaimButton`을 누른 뒤 HUD 젬이 0 그대로 — 스크린샷 `Logs/tdd-auto-loop/attendance-issue-2/play-2.png`
   - 지난 단계: 시나리오 OK, Red OK, Green OK, 화면 연결 OK, 완료 조건 검증 OK
   - Editor 상태: Play 멈춤 확인, PlayerPrefs 되돌림 확인
   - 작업 트리: 커밋하지 않은 변경이 남아 있다(`git status --porcelain` 결과 아래)
     - `M Assets/01_Scripts/Outgame/Attendance/4.Domain/Attendance.cs`
     - `M Assets/02_Prefab/UI/UI_AttendancePopup.prefab`
   ```

   - 「Editor 상태」 줄은 4-1 이후 단계에서 멈췄을 때만 쓴다. 서브에이전트가 `play_stopped`이나 `prefs_restored`를 거짓으로 돌려줬으면 그대로 적는다(예: `Play가 아직 켜져 있다`, `PlayerPrefs를 되돌리지 못한 키: ...`).

2. 커밋하지 않는다. 만든 파일과 변경은 되돌리지 않고 그대로 둔다. 사람이 이어서 볼 수 있게 하기 위해서다.
3. 「끝날 때」의 보고를 쓰고 끝낸다.

`.claude/hooks/domain-tests.sh`(Stop 훅)는 `4.Domain`에 커밋하지 않은 변경이 있으면 테스트를 돌려, 실패가 있으면 이 세션이 멈추지 못하게 막는다. STOP 뒤에 훅이 실패를 알리면 고치려 하지 말고 `자율 루프 STOP 상태다. issue-{N}.md의 「자율 루프 STOP」을 본다.` 한 줄만 쓰고 끝낸다.

---

## 0. 사전 점검

이 세션이 직접 한다. 서브에이전트를 띄우지 않는다.

- `Docs/features/{기능}/issues.md`에 `## 이슈 {N}.` 절이 있고, 그 안에 `### 완료 조건`이 있다.
- 완료 조건의 「EditMode 테스트」 묶음을 읽어 **EditMode 조건이 있는지** 정한다. 「없음」으로만 적혀 있으면 EditMode 조건이 없는 이슈다(이 값을 `has_editmode`라 부른다).
- 완료 조건의 「Play로 확인」 묶음의 항목 수를 센다(이 값을 `play_count`라 부른다). 4-3과 5-2에서 쓴다.
- `git status --porcelain`의 출력이 비어 있다. 추적하지 않는 파일(`??`)도 변경으로 본다.

STOP 조건

- 이슈 절이 없다 / 완료 조건이 없다
- 기능 폴더가 여럿인데 기능 이름을 주지 않았다
- `git status --porcelain`에 줄이 하나라도 있다. stop_reason에 그 줄들을 그대로 적는다.

---

## 1. 시나리오

### 요청

- `.claude/skills/test-scenarios/SKILL.md`를 Read하고 그대로 따른다. 인자는 `{기능} {N}`이다.
- 시그니처 승인(3)과 시나리오 승인(7)은 스스로 통과한다.
- `issue-{N}.md`가 이미 있으면 다시 쓰거나 이어 쓰지 말고 STOP한다.
- 시나리오를 쓸 때, **지금 있는 코드로 이미 통과할 것**(앞 이슈에서 구현한 멤버만 부르고 기대도 이미 맞는 것)은 그 줄 끝에 ` (이미 동작)`을 글자 그대로 붙인다. 확실하지 않으면 붙이지 않는다.
- EditMode 완료 조건이 없는 이슈면, 시그니처와 `## Play로 확인`만 적고 `## 테스트 시나리오`에는 `없음. EditMode 완료 조건이 없다.`라고 적는다.

### JSON

```json
{
  "step": "scenarios",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "issue_doc": "Docs/features/attendance/issue-2.md",
  "signature_files": [
    "Assets/01_Scripts/Outgame/Attendance/4.Domain/Attendance.cs",
    "Assets/01_Scripts/UI/Attendance/UI_AttendancePopup.cs"
  ],
  "test_folder": "Assets/01_Scripts/Tests/Editor/Attendance",
  "scenario_count": 14,
  "scenarios_by_kind": { "normal": 5, "boundary": 3, "exception": 6 },
  "already_working": [
    "[정상] AttendanceRewardTableSO.GetReward — 기획 테이블에서 day 1이면 new Currency(CurrencyType.Gem, 10)이다"
  ],
  "editmode_conditions": 5,
  "editmode_conditions_unmapped": 0,
  "play_conditions": 4,
  "adr_differences": [
    "ADR-5: 재화 지급 순서를 UseCase로 옮김 — 이유 한 문장"
  ]
}
```

### STOP 조건

- 서브에이전트가 STOP을 돌려준다(이미 있는 issue-{N}.md, 모호한 시그니처, ADR과 부딪힘 등)
- `has_editmode`가 참인데 `scenario_count`가 5보다 적다
- `editmode_conditions_unmapped`가 0이 아니다
- `has_editmode`가 거짓인데 `scenario_count`가 0이 아니다
- `issue_doc` 파일이 없다

`has_editmode`가 거짓이면 2(Red), 3(Green), 4-1~4-3, 5-1~5-2를 모두 건너뛰고 6으로 간다. 구현이 없으므로 화면 연결과 Play 확인도 하지 않는다. 완료 조건 전부를 「사람이 확인할 것」 목록에 남긴다.

---

## 2. Red

### 요청

- `.claude/skills/tdd-red/SKILL.md`를 Read하고 그대로 따른다. 인자는 `{기능} {N}`이다.
- 「시그니처가 이미 구현된 멤버의 모양을 바꾼다면 멈춰서 묻는다」는 곳은 STOP이다.
- 4(돌려서 red 확인)에서 테스트를 고치며 다시 돌리는 것은 스킬대로 한다. 보고하는 결과는 **마지막 실행**의 것이다.
- 새 테스트의 실패를 아래 셋으로 나눠 센다.
  - `not_implemented`(구현이 없어서): `message`에 `NotImplementedException`이 있다. `Assert.Throws`가 다른 예외를 기대했는데 `NotImplementedException`이 난 것도 여기다.
  - `not_yet_doing`(있는 코드가 아직 그 일을 하지 않아서): 이미 구현된 멤버를 불렀고, Assert의 기대값이 시나리오의 기대 동작과 같은데 실제 값이 다르다.
  - `other`(그 밖): 컴파일 오류, 테스트 준비 코드의 예외, 기대값이 시나리오와 다른 잘못된 Assert, 테스트를 돌리지 못함. 위 둘에 들지 않으면 모두 여기다.
- 처음부터 통과한 새 테스트는 그 테스트가 맡는 시나리오 줄을 함께 적는다.

### JSON

```json
{
  "step": "red",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "compile_errors": 0,
  "new_tests": 14,
  "failure_counts": { "not_implemented": 12, "not_yet_doing": 2, "other": 0 },
  "other_failures": [
    { "test": "AttendanceTests.준비_예시", "reason": "준비에서 NullReferenceException" }
  ],
  "passed_from_start": [
    {
      "test": "AttendanceRewardTableSOTests.기획_테이블에서_day_1이면_젬_10이다",
      "scenario": "[정상] AttendanceRewardTableSO.GetReward — 기획 테이블에서 day 1이면 new Currency(CurrencyType.Gem, 10)이다",
      "why": "이슈 1에서 구현한 GetReward를 부른다"
    }
  ],
  "existing_tests": { "total": 40, "passed": 40 },
  "stub_files": ["Assets/01_Scripts/Outgame/Attendance/4.Domain/Attendance.cs"],
  "test_files": ["Assets/01_Scripts/Tests/Editor/Attendance/AttendanceTests.cs"],
  "tests_changed_while_fixing": [
    "AttendanceTests.xxx — 준비를 리플렉션으로 바꿈(준비에서 stub을 불렀음)"
  ]
}
```

`other_failures`, `passed_from_start`, `tests_changed_while_fixing`은 없으면 빈 배열이다.

### STOP 조건

- 서브에이전트가 STOP을 돌려준다
- `compile_errors`가 0이 아니다
- `failure_counts.other`가 1 이상이다
- `passed_from_start`의 `scenario`가 1의 `already_working`에 없는 것이 하나라도 있다
- `already_working`에 있는 시나리오의 테스트가 실패했다(이미 동작한다고 본 판단이 틀렸다)
- `existing_tests.passed`가 `existing_tests.total`보다 적다
- `new_tests`가 1의 `scenario_count`와 다르다

Red가 끝나면 이 세션이 **Red 기준**을 적어 둔다. 3에서 쓴다. 둘 다 내용은 열지 않는 명령이다.

- `git status --porcelain -- Assets/01_Scripts/Tests`: 테스트 쪽 변경 파일 목록
- `git hash-object <test_files의 각 파일>`: 파일마다 해시. 새 테스트 파일은 아직 추적되지 않아 `git diff`에 나오지 않으므로 해시로 비교한다.

---

## 3. Green

### 요청

- `.claude/skills/tdd-green/SKILL.md`를 Read하고 그대로 따른다. 인자는 `{기능} {N}`이다.
- **테스트 파일(`Assets/01_Scripts/Tests/**`)은 고치지 않는다.** 테스트를 고쳐야만 통과할 것 같으면 STOP한다.
- 시그니처를 바꿔야만 구현할 수 있으면 STOP한다.
- 2(기준 상태)는 Red에서 `not_yet_doing`으로 센 테스트가 `NotImplementedException`이 아닌 이유로 실패하는 것을 정상으로 본다. 1에서 `(이미 동작)`으로 표시한 테스트가 처음부터 통과하는 것도 정상이다.
- 씬·프리팹·에셋은 만들지 않는다. 필요한 연결은 `editor_tasks`에 적는다. 4-1이 이 목록을 그대로 실행하므로, 한 줄에 **에셋 경로(씬 또는 프리팹) > 오브젝트 경로 > 컴포넌트의 필드 ← 넣을 것** 이 모두 드러나게 쓴다.
- 다시 하는 시도면 요청 맨 앞에 앞 시도의 `failing_tests`와 `stop_reason`을 붙인다.

### JSON

```json
{
  "step": "green",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "attempt": 1,
  "compile_errors": 0,
  "tests": { "total": 54, "passed": 54, "failed": 0 },
  "failing_tests": [
    { "test": "AttendanceTests.같은_날_다시_TryClaim하면_false를_돌려준다", "message": "Expected: False But was: True" }
  ],
  "lint_passed": true,
  "not_implemented_left": 0,
  "implemented_files": [
    "Assets/01_Scripts/Outgame/Attendance/4.Domain/Attendance.cs",
    "Assets/01_Scripts/Outgame/Attendance/3.Manager/AttendanceManager.cs"
  ],
  "test_files_changed": [],
  "editor_tasks": [
    "Assets/02_Prefab/UI/UI_AttendancePopup.prefab > UI_AttendancePopup(루트) > UI_AttendancePopup._claimButton ← 자식 ClaimButton"
  ],
  "missing_assets": [],
  "signature_or_adr_deviations": []
}
```

`failing_tests`는 통과했으면 빈 배열이다.

### 다시 하기와 STOP 조건

한 번의 시도가 **실패**인 경우:

- `status`가 `"STOP"`이 아닌데 `tests.failed`가 1 이상, `compile_errors`가 1 이상, `lint_passed`가 거짓, `not_implemented_left`가 1 이상 가운데 하나다
- JSON 모양이 틀렸다

실패면 새 서브에이전트로 다시 한다. 시도는 **최대 3번**이다. 3번째도 실패면 `[Green] STOP(3번 실패)`다.

바로 STOP하는 경우(다시 하지 않는다):

- 서브에이전트가 STOP을 돌려준다(테스트나 시그니처를 고쳐야 한다고 판단함)
- `test_files_changed`가 비어 있지 않다
- 이 세션이 같은 두 명령을 다시 돌려 **Red 기준과 다르다**(파일 목록이 다르거나 해시가 하나라도 다르다). 테스트를 고쳐서 통과시킨 것으로 본다.

---

## Unity 작업 공통 규칙

4-1, 4-3, 5-2 요청에 아래 블록을 **글자 그대로** 붙인다.

```text
[Unity 작업 공통 규칙]
- 시작하기 전에 ToolSearch로 쓸 unity-editor-mcp 도구를 불러온다(예: "select:mcp__unity-editor-mcp__start,mcp__unity-editor-mcp__stop,mcp__unity-editor-mcp__eval,mcp__unity-editor-mcp__set_field,mcp__unity-editor-mcp__simulate_pointer,mcp__unity-editor-mcp__game_view,mcp__unity-editor-mcp__wait,mcp__unity-editor-mcp__save,mcp__unity-editor-mcp__get_hierarchy"). 도구를 불러오지 못하거나 Editor에 연결되지 않으면 건너뛰지 말고 STOP한다.
- 컴파일이 끝났고 컴파일 오류가 0개인지 먼저 확인한다. 오류가 있으면 STOP한다.
- 스크립트(.cs)는 고치지 않는다. 고쳐야만 될 것 같으면 STOP한다.
- Assets/04_Animation, Unity가 생성한 파일(*.csproj, *.sln, *.slnx, Library, Temp, UserSettings)은 건드리지 않는다. 에셋을 옮기거나 이름을 바꾸지 않는다.
- save_all을 쓰지 않는다. 저장은 이 단계가 손댄 씬·프리팹·에셋만 하나씩 한다.
- 끝날 때(실패·STOP 포함) Play 모드가 켜져 있으면 반드시 stop한다.
```

## Play 확인 공통 규칙

4-3, 5-2 요청에 「Unity 작업 공통 규칙」 다음으로 아래 블록을 **글자 그대로** 붙인다.

```text
[Play 확인 공통 규칙]
- 확인할 것은 issues.md의 그 이슈 「Play로 확인」 Given-When-Then이다. 순서대로 하나씩, 항목마다 판정을 하나 낸다.
- Play 모드에서는 씬·프리팹을 고치거나 저장하지 않는다. Play를 끝낸 뒤에도 씬을 저장하지 않는다.
- 계정: 실제 사용자 계정을 쓰지 않는다. 테스트 전용 이메일 autoloop@test.local과 PasswordSpecification을 통과하는 비밀번호로 가입하거나 로그인한다. 키 모양은 Assets/01_Scripts/Outgame/Account/5.Repository/LocalAuthService.cs 등 저장소 코드를 읽어 알아낸다.
- PlayerPrefs
  - Given을 만들려고 바꾸거나 Play 중에 생길 키(테스트 계정, 재화, 출석 등)를 시작 전에 모두 적고, 있던 값은 eval로 읽어 둔다.
  - 끝나면 있던 키는 원래 값으로 되돌리고, 없던 키는 지운다. 테스트 계정의 키도 모두 지운다. 그 뒤 PlayerPrefs.Save()를 부른다.
  - PlayerPrefs.DeleteAll은 절대 쓰지 않는다. 사용자의 실제 저장 데이터가 지워진다.
- 날짜가 필요하면 기기 날짜를 바꾸지 않는다. 날짜를 저장한 PlayerPrefs 키를 바꿔 Given을 만든다.
- 준비(Given)는 eval로 해도 된다(PlayerPrefs 값 넣기, 로그인 입력란 채우기 등). 조작(When)은 simulate_pointer로 실제 화면 좌표를 누른다. 좌표는 eval로 대상 RectTransform의 화면 좌표(RectTransformUtility.WorldToScreenPoint, 원점은 왼쪽 아래)를 구해 쓴다. Button.onClick.Invoke()로 누르는 것을 대신하지 않는다.
- 판정(Then)은 eval로 상태를 읽어 한다: GameObject.activeInHierarchy, Button.interactable, TMP_Text.text, 매니저의 값 등. 화면 갱신을 기다려야 하면 wait를 쓴다.
- 항목마다 game_view 스크린샷을 Logs/tdd-auto-loop/{기능}-issue-{N}/{step}-{항목 번호}.png로 남긴다(Logs는 git이 무시한다). 스크린샷은 근거를 보탤 뿐, 판정은 eval로 읽은 값으로 한다.
- Play 중 Console에 난 예외와 오류를 모은다. 그 항목이 예외를 기대하는 경우가 아니면 fail의 근거다.
- 판정
  - "pass": Then이 모두 맞다.
  - "fail": Then 가운데 하나라도 틀리다. 오브젝트를 못 찾음, 연결이 비어 있음, 예상 못 한 예외도 fail이다.
  - "unable": 자동으로 재현하거나 읽을 수 없다(연출의 보기 좋은 정도, 기기 날짜 변경이 꼭 필요함, 앱 밖 동작 등). reason에 왜 못 했는지와 사람이 무엇을 보면 되는지 쓴다. 귀찮거나 어려워서는 unable이 아니다.
```

---

## 4-1. 화면 연결

Green의 `editor_tasks`가 비어 있으면 건너뛴다(`[연결] 건너뜀(editor_tasks 없음)`).

### 요청

- 「Unity 작업 공통 규칙」을 붙인다.
- Green의 `editor_tasks`와 `missing_assets`를 그대로 넣고, `editor_tasks`를 하나씩 **Edit 모드에서** 실행하게 한다. Play 모드가 켜져 있으면 먼저 stop한다.
- 할 수 있는 일
  - 직렬화 필드 연결(`set_field`)
  - 이미 있는 오브젝트에 이번 이슈의 스크립트 컴포넌트 붙이기
  - `Assets/02_Prefab`에 있는 프리팹을 씬의 맞는 묶음(Click, Game, UI, Manager, Sound) 아래에 놓기
  - 매니저용 빈 오브젝트를 GameScene의 Manager 묶음 아래에 만들고 매니저 컴포넌트를 붙이기
- 하지 않는 일
  - UI 오브젝트를 새로 만들기(CLAUDE.md: 제공된 UI 프리팹과 자식 이름을 그대로 쓴다). 필요한 자식이 없으면 `tasks_skipped`에 적는다.
  - 프리팹을 고쳐야 하는 연결을 씬 인스턴스에서 하기. `editor_tasks`가 프리팹 에셋을 가리키면 프리팹 에셋을 연다. 씬 인스턴스에 덮어쓰기(override)를 만들지 않는다.
  - `missing_assets`에 있는 에셋 만들기. 그 에셋이 필요한 일은 `tasks_skipped`에 적는다.
- ADR이나 issue-{N}.md가 비워 두기로 정한 것(예: ADR-7의 `ReadyBg`가 없는 칸)은 `tasks_skipped`에 이유와 함께 적고 STOP하지 않는다. 그 밖에 할 수 없는 일이 있으면 STOP한다.
- 연결이 끝나면 손댄 씬·프리팹을 하나씩 저장하고, 저장한 파일을 `wired_files`에 적는다. 새로 만든 파일이 있으면 그 `.meta`도 적는다.

### JSON

```json
{
  "step": "wiring",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "compile_errors": 0,
  "tasks_done": [
    { "task": "Assets/02_Prefab/UI/UI_AttendancePopup.prefab > UI_AttendancePopup(루트) > UI_AttendancePopup._claimButton ← 자식 ClaimButton", "how": "프리팹 에셋을 열어 set_field" }
  ],
  "tasks_skipped": [
    { "task": "Assets/02_Prefab/UI/UI_AttendancePopup.prefab > Slot7 > UI_AttendanceSlot._readyBg ← ReadyBg", "why": "Slot7에 ReadyBg가 없다. ADR-7대로 null로 둔다" }
  ],
  "wired_files": ["Assets/02_Prefab/UI/UI_AttendancePopup.prefab"],
  "play_stopped": true
}
```

### STOP 조건

- 서브에이전트가 STOP을 돌려준다
- `compile_errors`가 0이 아니다 / `play_stopped`이 거짓이다
- `tasks_done`과 `tasks_skipped`를 합친 수가 `editor_tasks` 수와 다르다
- `wired_files`에 `Assets/00.Scenes/`, `Assets/02_Prefab/`, `Assets/07_Data/` 밖의 파일이 있다
- 이 세션이 `git status --porcelain`으로 볼 때 `wired_files`의 파일이 변경으로 나오지 않는다(저장하지 않았다)

---

## 4-2. 완료 조건 검증

### 요청

- `subagent_type: "ac-verifier"`로 **새로** 띄운다. 인자는 `{기능} {N}`이다.
- `.claude/agents/ac-verifier.md`의 「검증」은 그대로 하되, 「출력」 마크다운 대신 아래 JSON을 쓴다.
- 4-1에서 씬·프리팹을 연결했다. `play` 항목의 `wiring`에는 ac-verifier.md대로 guid를 Grep한 결과를 `"있음"` 또는 `"없음"`으로 적는다.
- Play로 확인 조건은 코드를 따라가 판정하되, 이 판정은 STOP 근거로 쓰지 않는다. 실제 동작은 4-3에서 Play로 확인한다.

### JSON

```json
{
  "step": "verify",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "editmode": [
    {
      "condition": "0칸, 날짜 없음에서 2026-12-08로 상태를 물으면 Claimable이고 받을 칸은 1",
      "verdict": "met",
      "evidence": "AttendanceTests.처음이면_Claimable이다 / Attendance.cs:42",
      "missing": null
    }
  ],
  "play": [
    {
      "condition": "ClaimButton을 누르면 HUD의 젬이 10 오른다",
      "verdict": "met",
      "wiring": "있음",
      "how_to_check": "출석 창의 ClaimButton을 누르고 HUD 젬 텍스트가 10 오르는지 본다",
      "missing": null
    }
  ],
  "boundaries": [
    { "boundary": "7칸의 다음 날", "test": "AttendanceTests.칠칸_다음_날이면_체크는_0이다" },
    { "boundary": "받은 칸 수 8", "test": null }
  ],
  "suggested_scenarios": [
    "[경계] Attendance 생성자 — 받은 칸 수가 8이면 ArgumentOutOfRangeException을 던진다"
  ]
}
```

`verdict`는 `"met"`, `"partial"`, `"unmet"` 가운데 하나다(ac-verifier의 ✅, ⚠️, ❌).

### STOP 조건

- 서브에이전트가 STOP을 돌려준다
- `editmode`의 항목 수가 issues.md의 EditMode 완료 조건 수와 다르다
- `editmode`에 `verdict`가 `"met"`이 아닌 것이 하나라도 있다

`play`, `boundaries`, `suggested_scenarios`는 STOP 근거가 아니다. `play`의 `how_to_check`는 4-3 요청에 넣고, 나머지는 6에서 사람이 볼 목록으로 옮긴다.

---

## 4-3. Play 확인

`play_count`가 0이면 건너뛴다(`[Play] 건너뜀(Play 완료 조건 없음)`).

### 요청

- 「Unity 작업 공통 규칙」과 「Play 확인 공통 규칙」을 붙인다. `{step}`은 `play`다.
- 기능 이름, 이슈 번호, 4-2의 `play` 배열(`how_to_check`와 `missing` 참고용), 4-1의 `tasks_skipped`를 넣는다.

### JSON

```json
{
  "step": "play",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "conditions": [
    {
      "condition": "ClaimButton을 누르면 HUD의 젬이 10 오른다",
      "verdict": "pass",
      "evidence": "누르기 전 Gem=0, 누른 뒤 Gem=10 / Slot1/Check activeInHierarchy=true / ClaimButton.interactable=false / MessageText=\"내일 다시 와 주세요\"",
      "screenshot": "Logs/tdd-auto-loop/attendance-issue-2/play-2.png",
      "reason": null
    }
  ],
  "console_errors": [],
  "prefs_touched": ["autoloop@test.local_Password", "autoloop@test.local_Gem"],
  "prefs_restored": true,
  "play_stopped": true
}
```

`verdict`는 `"pass"`, `"fail"`, `"unable"` 가운데 하나다. `reason`은 `fail`과 `unable`일 때 쓰고 `pass`면 `null`이다. `console_errors`는 없으면 빈 배열이다.

### STOP 조건

- 서브에이전트가 STOP을 돌려준다
- `conditions`의 항목 수가 `play_count`와 다르다
- `verdict`가 `"fail"`인 항목이 하나라도 있다
- `prefs_restored`나 `play_stopped`가 거짓이다

`unable` 항목은 STOP 근거가 아니다. 6에서 사람이 확인할 목록으로 옮긴다.

Play 확인이 끝나면 이 세션이 `git status --porcelain`을 돌려, 7의 커밋 대상 밖에 새로 생긴 변경(Play가 바꾼 폰트 에셋 등)을 적어 둔다. 고치거나 되돌리지 않는다. 「끝날 때」 보고에 그대로 쓴다.

---

## 5-1. Refactor

### 요청

- `.claude/skills/tdd-refactor/SKILL.md`를 Read하고 그대로 따른다. 인자는 `{기능} {N}`이다.
- 5(고칠 목록 승인)는 스스로 통과한다. 표의 모든 항목을 승인한 것으로 본다. 「이 스킬 밖」 항목(시그니처·직렬화 필드 변경)은 승인하지 않고 `out_of_scope`에 적는다.
- 2(기준 상태)에서 테스트가 하나라도 실패하면 STOP한다.
- 6의 항목별 되돌리기는 스킬대로 한다. 되돌려도 green이 돌아오지 않으면 STOP한다.
- 씬·프리팹은 고치지 않는다. Play 확인은 5-2가 하므로 이 단계에서는 Play하지 않는다.

### JSON

```json
{
  "step": "refactor",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "baseline_green": true,
  "proposed": 3,
  "applied": [
    { "where": "Assets/01_Scripts/Outgame/Attendance/4.Domain/Attendance.cs:58", "what": "같은 날짜 비교 중복을 private 메서드로 합침" }
  ],
  "skipped": [
    { "where": "Assets/01_Scripts/UI/Attendance/UI_AttendancePopup.cs:31", "why": "되돌린 뒤 다른 방법도 테스트가 깨짐" }
  ],
  "out_of_scope": [],
  "play_recheck": [
    "UI_AttendancePopup.cs:31 — 창을 열어 ClaimButton 활성화가 그대로인지 본다"
  ],
  "final": { "compile_errors": 0, "tests_total": 54, "tests_passed": 54, "lint_passed": true },
  "changed_files": ["Assets/01_Scripts/Outgame/Attendance/4.Domain/Attendance.cs"]
}
```

### STOP 조건

- 서브에이전트가 STOP을 돌려준다
- `baseline_green`이 거짓이다
- `final.compile_errors`가 0이 아니다 / `final.tests_passed`가 `final.tests_total`보다 적다 / `final.lint_passed`가 거짓이다(리팩터 뒤 테스트가 깨졌다)
- `changed_files`에 `Assets/01_Scripts/Tests/`가 있다
- `changed_files`에 `.cs`가 아닌 파일(씬·프리팹 등)이 있다

---

## 5-2. Play 재확인

5-1의 `applied`가 비어 있으면 코드가 바뀌지 않았으므로 건너뛴다(`[Play 재확인] 건너뜀(반영한 리팩터 없음)`). `play_count`가 0이고 `play_recheck`도 비어 있으면 건너뛴다.

### 요청

- 「Unity 작업 공통 규칙」과 「Play 확인 공통 규칙」을 붙인다. `{step}`은 `recheck`다.
- issues.md의 「Play로 확인」을 **처음부터 모두** 다시 확인한다. 리팩터가 테스트로 지키지 않는 매니저·UI를 고쳤을 수 있기 때문이다.
- 5-1의 `play_recheck` 항목도 하나씩 조건으로 더해 확인한다. 순서는 「Play로 확인」 항목 다음이다.
- JSON 모양은 4-3과 같고 `step`만 `"recheck"`다.

### STOP 조건

- 4-3의 STOP 조건과 같다. 단, `conditions`의 항목 수는 `play_count` + `play_recheck` 수와 같아야 한다.
- 4-3에서 `pass`였던 항목이 `unable`이 된 것도 STOP이다(같은 조건을 이번에는 확인하지 못했다).

끝나면 4-3과 같이 `git status --porcelain`으로 커밋 대상 밖의 변경을 적어 둔다.

---

## 6. 이슈 기록

이 세션이 직접 한다. 커밋 **앞에** 해서 기록이 커밋에 함께 들어가게 한다. 뒤에 하면 작업 트리가 다시 더러워져 범위의 다음 이슈가 사전 점검에서 멈춘다.

`issue-{N}.md` 맨 끝에 아래 절을 붙인다. 다른 절은 고치지 않는다.

```markdown
## 자율 루프 결과

> 2026-12-08, /tdd-auto-loop로 진행. 화면 연결과 Play 확인도 루프가 했다. 자동으로 확인하지 못한 것만 「사람이 확인할 것」에 남긴다.

| 단계 | 결과 | 비고 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 14개 (정상 5, 경계 3, 예외 6), 이미 동작 0개 |
| Red | OK | 구현 없음 12, 아직 안 함 2, 그 밖 0 |
| Green | OK | 2번째 시도, 테스트 54개 통과 |
| 화면 연결 | OK | 3건 연결, 1건 건너뜀 |
| 완료 조건 검증 | OK | EditMode 5개 모두 충족 |
| Play 확인 | OK | 4개 중 통과 3, 확인 못 함 1 |
| Refactor | OK | 3건 중 2건 반영, 1건 건너뜀 |
| Play 재확인 | OK | 6개 중 통과 5, 확인 못 함 1 |

### 화면 연결

- [x] (4-1의 `tasks_done` 한 줄씩)
- 건너뜀: (4-1의 `tasks_skipped`와 이유)

### Play로 확인한 완료 조건

- [x] (재확인 결과가 `pass`인 조건. 재확인을 건너뛰었으면 4-3 결과)
  - 근거: (`evidence`) / 스크린샷 `Logs/...png`

### 사람이 확인할 것

- [ ] (`unable` 항목의 조건, 그 아래 한 줄로 `reason`)
- [ ] (Green의 `missing_assets`)

### 검증이 남긴 것

- 경계 빈 곳: (검증의 `boundaries` 가운데 `test`가 `null`인 것)
- 더할 시나리오: (검증의 `suggested_scenarios`)
```

- 건너뛴 단계는 표에 `건너뜀`과 이유를 적는다. 비어 있는 소절은 `없음`이라고 적는다.
- 스크린샷은 `Logs/`에 있어 커밋되지 않는다. 경로만 적는다.
- EditMode 완료 조건이 없는 이슈는 「사람이 확인할 것」에 issues.md의 완료 조건을 **모두** 옮기고, 그 위에 `> 이 이슈는 EditMode 완료 조건이 없어 Red·Green·화면 연결·Play 확인을 건너뛰었다. 구현 코드는 만들지 않았다.`를 적는다.

---

## 7. 커밋

### 요청

- 이번 이슈의 파일만 `git add`한다. 대상은 아래를 합친 것이다.
  - `issue_doc`
  - Red의 `stub_files`, `test_files`
  - Green의 `implemented_files`
  - 화면 연결의 `wired_files`
  - Refactor의 `changed_files`
  - 위 파일의 `.meta`, 그리고 새로 만든 폴더의 `.meta`(Unity가 만든 것)
- `git add -A`, `git add .`을 쓰지 않는다. 위 목록에 없는 변경(Unity가 바꾼 폰트·`.slnx` 등)은 그대로 둔다.
- 메시지 첫 줄은 `feat: 출석 이슈 {N} {issues.md의 제목}`이다(예: `feat: 출석 이슈 2 오늘 보상 받기`). 기능이 출석이 아니면 `출석` 자리에 그 기능의 한국어 이름을 쓴다. EditMode 완료 조건이 없어 문서만 커밋하면 `docs: 출석 이슈 {N} {제목} 시나리오와 Play 확인 목록`이다.
- 메시지 끝에 시스템이 정한 공동 작성자 줄을 붙인다.
- pre-commit 훅(`dotnet format`)이 실패하면 `--no-verify`로 넘기지 않고 STOP한다.
- 브랜치를 만들지 않고, 푸시하지 않는다.

### JSON

```json
{
  "step": "commit",
  "issue": 2,
  "status": "OK",
  "stop_reason": null,
  "commit": "a1b2c3d",
  "message": "feat: 출석 이슈 2 오늘 보상 받기",
  "files": [
    "Docs/features/attendance/issue-2.md",
    "Assets/01_Scripts/Outgame/Attendance/4.Domain/Attendance.cs",
    "Assets/01_Scripts/Outgame/Attendance/4.Domain/Attendance.cs.meta",
    "Assets/02_Prefab/UI/UI_AttendancePopup.prefab"
  ],
  "left_uncommitted": [" M Assets/06_Font/LilitaOne SDF.asset"]
}
```

`left_uncommitted`는 커밋 뒤 `git status --porcelain`의 줄 그대로다.

### STOP 조건

- 서브에이전트가 STOP을 돌려준다(훅 실패 등)
- 이 세션이 `git log -1 --name-only`로 본 파일 목록이 `files`와 다르다
- `files`에 위 대상 목록 밖의 파일이 있다

범위로 돌리는 중이고 `left_uncommitted`가 비어 있지 않으면, 다음 이슈는 사전 점검에서 그 줄들을 이유로 STOP한다. 예외를 두지 않는다. Play가 폰트 에셋 등을 바꾸면 범위 실행이 여기서 멈출 수 있다.

---

## 끝날 때

이슈마다 아래를 채팅에 쓰고 끝낸다. 범위로 돌렸으면 돌린 이슈 순서대로 쓴다. 시작하지 못한 이슈는 `시작하지 않음(이슈 {M} STOP)`으로 한 줄만 쓴다.

```markdown
## 이슈 2. 오늘 보상 받기 — OK (커밋 a1b2c3d)

| 단계 | 결과 | 비고 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 14개 |
| Red | OK | 구현 없음 12, 아직 안 함 2 |
| Green | OK | 2번째 시도 |
| 화면 연결 | OK | 3건 연결, 1건 건너뜀 |
| 완료 조건 검증 | OK | EditMode 5/5 |
| Play 확인 | OK | 통과 3/4, 확인 못 함 1 |
| Refactor | OK | 2건 반영 |
| Play 재확인 | OK | 통과 5/6, 확인 못 함 1 |
| 커밋 | OK | a1b2c3d |

### 사람이 확인할 것
- [ ] Given ... When ... Then ...
  - 확인 못 한 이유: ...

### 커밋하지 않고 남은 변경
- ` M Assets/06_Font/LilitaOne SDF.asset` (Play 확인 중 생김)
```

- STOP이면 제목 줄을 `— STOP({단계}: {이유})`로 쓰고, 표는 STOP한 단계까지만 쓴다. 「사람이 확인할 것」에는 아직 `pass`를 받지 못한 issues.md의 「Play로 확인」 항목을 옮긴다.
- EditMode 완료 조건이 없어 Red·Green을 건너뛴 이슈는 「구현 코드는 만들지 않았다」를 표 아래 한 줄로 적는다.
- 「커밋하지 않고 남은 변경」이 없으면 그 소절을 쓰지 않는다.
