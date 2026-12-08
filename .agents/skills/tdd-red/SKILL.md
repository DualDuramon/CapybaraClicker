---
name: tdd-red
description: 이슈의 승인된 시나리오로 실패하는 NUnit EditMode 테스트와 컴파일용 stub을 작성하고 Red를 확인한다. 입력은 기능 이름(선택)과 이슈 번호다.
---

저장소 루트의 `.claude/skills/tdd-red/SKILL.md`를 읽고 따른다. 원본의 `$ARGUMENTS`에는 사용자 요청에 적힌 기능 이름과 이슈 번호를 사용한다. 원본의 EditMode 실행 결과를 기준으로 의도한 Red와 기존 테스트 통과를 확인한다. Claude Code의 Stop 훅에 관한 절은 해당 훅을 실제로 실행하는 환경에 적용한다.
