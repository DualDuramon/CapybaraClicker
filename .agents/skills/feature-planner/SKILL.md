---
name: feature-planner
description: 새 기능의 기획 문서를 작성한다. 기능 정의서와 스펙 인터뷰를 바탕으로 확정 스펙, PRD, ADR, 구현 범위, 수직 슬라이스 이슈를 Docs/features 아래에 정리한다. 입력은 기능 폴더 이름이다.
---

저장소 루트의 `.claude/skills/feature-planner/SKILL.md`를 읽고 따른다. 원본의 `$ARGUMENTS`에는 사용자 요청에 적힌 기능 폴더 이름을 사용한다. 원본이 다음 단계로 넘어가기 전에 사용자 결정을 요구하면 그 답을 받아 반영한다. `test-scenarios`를 다음 단계로 안내할 때는 Codex 호출 형식인 `$test-scenarios <기능> 1`을 사용한다.
