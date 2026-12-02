# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 프로젝트 개요

카피바라를 주인공으로 한 2D 방치형 클리커 게임입니다. 엔진은 **Unity 6000.3.22f1**이고 URP 2D 렌더러(`Assets/Settings/Renderer2D.asset`)를 씁니다.

현재는 초기 단계입니다. 아트, 프리팹, 씬 뼈대는 있지만 게임 로직 스크립트는 아직 없습니다. `Assets/01_Scripts/Test.cs`는 어떤 씬이나 프리팹에서도 참조하지 않는 테스트 파일입니다. 아직 없는 매니저나 시스템을 있다고 가정하지 마세요.

에셋으로 추정한 기획 범위는 다음과 같습니다.
- 클릭 데미지(DMG)와 초당 데미지(DPS)
- 재화 2종: 골드, 젬
- 업그레이드 5종: duck, farm, hat, orange, spa
- 7일 출석 보상 팝업
- 이메일/비밀번호 로그인 화면

## 명령어

```sh
# 최초 1회: 로컬 dotnet 도구(Husky.Net) 복원 후 git hook 설치 (core.hooksPath = .husky)
dotnet tool restore
dotnet husky install

# 코드 스타일 검사 (pre-commit hook과 동일)
dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn

# 자동 수정
dotnet format Tools/Lint/Lint.csproj --severity warn
```

- 빌드와 실행은 Unity 에디터에서 합니다. 별도 빌드 스크립트나 CI는 없습니다.
- `com.unity.test-framework` 패키지는 설치돼 있지만, 테스트 어셈블리나 테스트 코드는 아직 없습니다.
- 루트의 `*.csproj`와 `CapybaraClicker.slnx`는 Unity가 자동 생성합니다. `*.csproj`는 gitignore 대상이지만 `Tools/Lint/Lint.csproj`만 예외로 커밋됩니다.

## 커밋 메시지 규칙

첫 줄은 `<type>: <내용>` 형식이어야 하고, `.husky/commit-msg` 훅이 이를 강제합니다. 형식이 틀리면 커밋이 거부됩니다. scope(`feat(ui):`)는 허용하지 않습니다.

| type | 용도 | 예 |
|---|---|---|
| feat | 기능 추가 | `feat: 카피바라 클릭 구현` |
| fix | 버그 수정 | `fix: 빈 곳을 눌러도 골드가 오르던 문제 수정` |
| refactor | 동작은 그대로 두고 구조 변경 | `refactor: 피드백을 컴포넌트로 분리` |
| asset | 그림, 소리, 폰트 | `asset: 타이틀 배경 이미지 추가` |
| docs | 문서 | `docs: 규칙 파일 갱신` |
| test | 테스트 | `test: 재화 규칙 테스트 추가` |
| chore | 설정, 패키지 등 그 밖의 작업 | `chore: 프로젝트 셋업과 규칙 추가` |

`Merge `, `Revert `, `fixup! `, `squash! `로 시작하는 git 자동 생성 메시지는 검사하지 않습니다.

## 코드 스타일 검사 구조 (주의)

- 스타일 규칙은 `.editorconfig`에 있습니다.
  - private 필드: `_camelCase`
  - private `const`와 `private static readonly`: `PascalCase`
  - 접근 제한자 명시 필수 (IDE0040)
  - Allman 중괄호, 공백 4칸 들여쓰기
- `Tools/Lint/Lint.csproj`는 커밋 검사 전용 프로젝트이고 빌드에는 쓰지 않습니다. 게임 스크립트를 `<Compile Include>`로 끌어와 `dotnet format`의 대상으로 삼습니다.
- 검사 대상은 `Assets/01_Scripts/**/*.cs`입니다. `.editorconfig` 섹션 헤더와 `Lint.csproj`의 Include 경로가 둘 다 이 폴더 이름과 일치해야 하므로, 폴더 이름을 바꾸면 두 곳을 함께 고치세요. 어긋나면 검사가 아무 파일도 보지 않고 조용히 통과합니다.
- `Lint.csproj`에는 UnityEngine 참조가 없지만, `using UnityEngine;`이 있어도 `dotnet format`은 스타일 경고(IDE0040, IDE1006)를 정상적으로 보고합니다.
- `Assets/01_Scripts/Test.cs`는 현재 이 규칙을 어겨(`Score` 필드 접두사 없음, `Start()` 접근 제한자 없음) 검사에서 실패합니다. 고치기 전에는 pre-commit이 커밋을 막습니다.

## 에셋 구조와 규칙

- 폴더 번호 접두사: `00.Scenes`, `01_Scripts`, `02_Prefab`, `03_Sprite`, `04_Animation`, `05_Audio`, `06_Font`
  - `00.Scenes`만 점(`.`)을 쓰고 나머지는 언더스코어를 씁니다.
  - 경로를 하드코딩할 때 철자를 정확히 확인하세요.
- `02_Prefab`과 `03_Sprite`는 `Ingame/`과 `UI/` 하위 폴더로 나뉩니다.
- 스프라이트 이름 접두사가 용도를 나타냅니다.
  - UI 화면: `Login_`, `Main_`, `Attend_`
  - 아이콘: `UI_ic_`
  - 장식: `Spr_deco_`
  - 인게임: `Ingame_`
- UI 프리팹 이름은 `UI_` 접두사를 씁니다. 예: `UI_Login`, `UI_AttendancePopup`, `UI_UpgradeItem`. 단, `HUD`는 예외입니다.
- 메인 씬은 `Assets/00.Scenes/GameScene.unity`입니다.
  - 루트 계층이 `------------ Click / Sound / UI / Manager / Game ------------` 형태의 구분용 빈 오브젝트로 나뉩니다.
  - 새 오브젝트는 해당 그룹 아래에 배치하세요.
- **알려진 문제:** `ProjectSettings/EditorBuildSettings.asset`가 존재하지 않는 `Assets/00.Scenes/SampleScene.unity`를 가리킵니다. 빌드 전에 `GameScene.unity`로 바꿔야 합니다.
- 입력은 **새 Input System 전용**입니다(`activeInputHandler: 1`). 레거시 `UnityEngine.Input` API를 쓰면 런타임 예외가 납니다. 입력 액션 정의는 `Assets/Settings/InputSystem_Actions.inputactions`에 있습니다.
- 폰트는 TextMesh Pro SDF 에셋을 씁니다.
  - 한글: `ONE-Mobile-POP SDF`
  - 영문/숫자: `LilitaOne SDF`
- 에셋을 옮기거나 이름을 바꿀 때는 `.meta` 파일도 함께 다뤄야 GUID 참조가 깨지지 않습니다.

## 환경 메모

- Windows 환경이며 경로에 한글(`문서`)이 들어 있습니다.
- Windows PowerShell 5.1의 `Get-Content`는 BOM 없는 UTF-8 파일(`Lint.csproj`, `.gitignore`의 한글 주석 등)을 CP949로 읽어 한글이 깨져 보입니다. 파일이 손상된 것은 아닙니다. Read 도구를 쓰거나 `-Encoding UTF8`을 지정하세요.
- `.husky/*` 파일은 LF 줄바꿈을 유지해야 합니다(`.gitattributes`).
