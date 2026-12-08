---
name: tdd-auto-loop
description: 이슈의 시나리오, Red, Green, Unity 연결과 완료 조건 검증, Refactor, 커밋까지 TDD 작업을 순서대로 진행한다. 입력은 기능 이름(선택)과 이슈 번호 또는 범위다.
---

저장소 루트의 `.claude/skills/tdd-auto-loop/SKILL.md`를 읽고 따른다. 원본의 `$ARGUMENTS`에는 사용자 요청에 적힌 기능 이름과 이슈 번호 또는 범위를 사용한다.

- Claude Code의 `Agent` 호출은 Codex 서브에이전트 도구로 수행한다. 단계마다 새 서브에이전트를 띄우고 이전 단계의 결과를 받은 뒤 다음 단계로 넘어간다. 단계 프롬프트에 이슈 인자와 원본이 지정한 파일 경로를 포함한다.
- `subagent_type: "ac-verifier"` 호출은 새 검증 서브에이전트에 `.claude/agents/ac-verifier.md`의 검증 지침을 읽도록 지시하는 방식으로 수행한다. 코드·테스트·문서는 읽기 전용으로 검토하게 하고, Play 확인은 원본의 별도 단계에 맡긴다. 결과는 원본 루프가 지정하는 JSON 형식으로 받는다.
- Claude Code의 Stop 훅 전용 절은 해당 훅을 실제로 실행하는 환경에 적용한다. 각 단계의 테스트와 Git 훅은 원본 절차에 따라 확인한다.
