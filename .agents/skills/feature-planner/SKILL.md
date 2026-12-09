---
name: feature-planner
description: 새 기능의 확정 스펙, 구조 결정 ADR, 수직 슬라이스 태스크를 인터뷰로 작성한다. 입력은 기능 폴더 이름이다.
---

저장소 루트의 `.claude/skills/feature-planner/SKILL.md`를 읽고 따른다. 원본의 `$ARGUMENTS`에는 사용자 요청에 적힌 기능 폴더 이름을 사용한다.

원본의 `AskUserQuestion`은 사용 가능한 사용자 질문 도구로 대신한다. 도구가 없거나 필요한 질문을 지원하지 않으면 채팅으로 질문한다. 각 문서를 저장한 뒤에는 사용자 확인을 받고 다음 단계로 진행한다.
