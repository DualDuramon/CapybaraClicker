# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 게임

세로 화면 2D 클리커다. 카피바라를 눌러 골드를 벌고, 골드로 업그레이드를 산다. Unity 6000.3.22f1과 URP 2D Renderer(`Assets/Settings/Renderer2D.asset`)를 기준으로 하며, 씬은 `Assets/00.Scenes/GameScene.unity` 하나다. UI 캔버스의 기준 해상도는 1080×2400이다(`HUD`, `UI_Login`의 CanvasScaler).

## 범위

- 만드는 것: 카피바라 클릭, 오리 자동 공격, 골드와 젬, 손맛 연출과 대미지 플로터, 연출 오브젝트 풀링(`ObjectSpawnManager`), 업그레이드 5종, 이메일 로그인과 회원가입, 출석체크 7칸, 게임 서버 저장, 피버 모드, 룰렛
- 만들지 않는 것: 동료 3종과 동료 탭, 상점·결제·광고, 퀘스트, 랭킹·공지·펀챗, 소셜 로그인, 보너스 카피바라, 통계 화면
- 요청에 없는 기능은 추가하지 않는다.

## 용어

| 기획의 말 | 코드 이름 |
| --- | --- |
| 카피바라 | Capybara |
| 오리의 자동 공격 | AutoClicker |
| 골드·젬 | CurrencyType.Gold, CurrencyType.Gem |
| 재화 | Currency |
| 클릭 파워·자동 파워 | ClickPower, AutoPower |
| 업그레이드 | UpgradeType, UpgradeSpec |
| 계정 | Account, PlayerId |
| 출석 | AttendanceManager |

## 파일 자리

- 번호 폴더: `00.Scenes`, `01_Scripts`, `02_Prefab`, `03_Sprite`, `04_Animation`, `05_Audio`, `06_Font`, `07_Data`. `00.Scenes`만 점(`.`)이고 나머지는 언더스코어다. 경로를 쓸 때 철자를 확인한다.
- 스크립트는 `Assets/01_Scripts`, 기획 값은 `Assets/07_Data`에 둔다.
- 프리팹은 `Assets/02_Prefab`의 `Ingame`(Stage, Capybara, Duck, DamageFloater)과 `UI`(HUD, UI_UpgradeItem, UI_Login, UI_AttendancePopup)로 나눈다. `Assets/04_Animation`의 클립과 Animator Controller는 요청 없이 고치지 않는다.
- GameScene의 Hierarchy 루트는 구분용 빈 오브젝트 다섯 묶음이다. 순서는 Click, Game, UI, Manager, Sound이고 이름은 `------------ Game      -------------`처럼 양옆에 하이픈이 붙는다. 새 오브젝트도 맞는 묶음 아래에 둔다.
  - Main Camera와 Global Light 2D는 묶음 밖 루트에 있다.
  - Stage, Capybara, Duck 프리팹은 Game 아래에 있다. Capybara는 루트에 Box Collider 2D, 자식 `Visual`에 Sprite Renderer와 Animator가 있다. Duck은 루트에 Sprite Renderer와 Animator가 있다.
  - HUD(Canvas)는 UI 아래에 있다. EventSystem과 InputSystemUIInputModule은 UI 묶음 오브젝트에 붙어 있다.
  - 배경음 `BGM_Channel`(AudioSource)은 Sound 아래에 있다.
- Unity가 생성한 파일과 폴더(`*.csproj`, `*.sln`, `*.slnx`, `Library`, `Temp`, `Logs`, `UserSettings`)는 손으로 고치지 않는다. 직접 만든 `Tools/Lint/Lint.csproj`만 예외로 커밋한다.
- 씬·프리팹 수정과 에셋 이동은 Unity Editor에서 하고, `.meta` 파일은 에셋과 함께 관리한다.

## UI

- 제공된 UI 프리팹과 자식 이름을 그대로 사용한다. 코드로 UI를 새로 만들지 않는다.
- uGUI와 TextMeshPro를 사용한다. 기본 TMP 글꼴 대신 `Assets/06_Font`의 `LilitaOne SDF`(원본 `LILITAONE-REGULAR.TTF`)와 `ONE-Mobile-POP SDF` 에셋을 쓰고, 세로 화면에서 배치를 확인한다.

## 입력

- 신형 Input System만 쓴다(`activeInputHandler: 1`). 누름은 `Pointer.current`로 받고 `Input.GetMouseButtonDown` 같은 레거시 API는 쓰지 않는다.
- 액션 파일은 `Assets/Settings/InputSystem_Actions.inputactions`다. uGUI의 EventSystem에는 `InputSystemUIInputModule`을 쓴다.

## 코드 규칙

Microsoft .NET 코딩 컨벤션을 따른다.

| 대상 | 규칙 | 예 |
| --- | --- | --- |
| 클래스·메서드·프로퍼티·이벤트 | PascalCase | `Capybara`, `ClickPower` |
| private 필드 | _camelCase | `_clickPower` |
| 매개변수·지역 변수 | camelCase | |
| const·static readonly | PascalCase | |
| 인터페이스 | I + PascalCase | |
| 들여쓰기 | 공백 4칸 | |
| 중괄호 | 새 줄에서 연다 | |

Unity에서 더 지키는 것:

- 인스펙터로 내보낼 필드는 `[SerializeField] private _camelCase`로 쓴다. public 필드를 쓰지 않는다.
- `Awake`, `Update` 같은 Unity 메서드에도 `private`을 적는다.
- 싱글톤이 필요한 MonoBehaviour는 `_instance`, `Instance`, 중복 파괴 로직을 직접 쓰지 말고 `SingletonBehaviour<T>`(`Assets/01_Scripts/Common/SingletonBehaviour.cs`)를 상속한다(예: `GameManager : SingletonBehaviour<GameManager>`). `Awake`를 override해야 하면 `protected override void Awake()`에서 `base.Awake()`를 먼저 호출한다.
- 매니저는 UI를 모른다. `GameManager` 같은 매니저는 `TextMeshProUGUI` 등 UI 타입을 필드로 들거나 UI 클래스를 참조하지 않는다. 의존은 UI → 매니저 한 방향으로만 둔다. 데이터가 바뀌면 매니저가 `event Action`(예: `OnCurrencyChanged`)을 일으키고, UI가 구독해서 그때만 Refresh한다(옵저버 패턴). UI는 `Update`에서 매 프레임 Refresh하지 않고, `Start`에서 구독하고 `OnDestroy`에서 해제한다.
- 코드에 한국어 주석을 단다. 클래스 위에 무엇을 하는 클래스인지 한 줄, 메서드 안에는 단계마다 한 줄을 적는다.

함수를 나눌 때:

- 재사용하지 않는 로직은 과도하게 추상화하지 않는다. 한 곳에서만 쓰는 로직을 잘게 쪼개 헬퍼를 늘리지 않는다.
- 분리는 1~2단계까지만 한다. `Update` → `HandleClick`처럼 한두 단계 안에서 끝내고, 그 아래로 더 파고들지 않는다.

## 작업 방식

- 요청받은 범위 밖의 파일을 고치지 않는다.
- 코드를 고친 뒤에는 Console에 컴파일 오류가 없는지 확인한다.

## 커밋

git hook은 `.husky/`에 있고 `core.hooksPath`가 `.husky`로 설정돼 있다.

### 브랜치

- 사용자가 따로 명령하지 않으면 브랜치를 만들지 않는다. 지금 선택된 브랜치에서 그대로 작업하고 커밋한다.
- 현재 브랜치가 `main`이어도 마찬가지다. 새 브랜치를 파서 옮기지 않는다.

### 커밋·푸시 단위

- 변경사항이 많으면 한 번에 커밋하고 푸시하지 않는다. 의미 있는 작업 단위(기능, 리팩터링, 문서, 설정 등)로 나눈다.
- 나눈 단위마다 따로 커밋하고 푸시한다. 한 커밋에는 한 가지 목적만 담고, 메시지의 type도 그 목적에 맞춘다.
- 작업과 무관한 변경(Unity가 자동으로 바꾼 파일, 테스트용 임시 값 등)은 커밋에 섞지 않고 남겨 둔다.

### 메시지 형식

첫 줄은 `<type>: <내용>` 형식이어야 하고, `.husky/commit-msg`가 이를 강제한다. 틀리면 커밋이 거부된다. scope(`feat(ui):`)는 허용하지 않는다. `Merge `, `Revert `, `fixup! `, `squash! `로 시작하는 git 자동 생성 메시지는 검사하지 않는다.

| type | 용도 | 예 |
| --- | --- | --- |
| feat | 기능 추가 | `feat: 카피바라 클릭 구현` |
| fix | 버그 수정 | `fix: 빈 곳을 눌러도 골드가 오르던 문제 수정` |
| refactor | 동작은 그대로 두고 구조 변경 | `refactor: 피드백을 컴포넌트로 분리` |
| asset | 그림, 소리, 폰트 | `asset: 타이틀 배경 이미지 추가` |
| docs | 문서 | `docs: 규칙 파일 갱신` |
| test | 테스트 | `test: 재화 규칙 테스트 추가` |
| chore | 설정, 패키지 등 그 밖의 작업 | `chore: 프로젝트 셋업과 규칙 추가` |

### 코드 스타일 검사

pre-commit이 아래 명령을 실행한다.

```sh
dotnet format Tools/Lint/Lint.csproj --verify-no-changes --severity warn
```

- 규칙은 `.editorconfig`에 있다. private 필드 `_camelCase`, private `const`와 `private static readonly` PascalCase, 접근 제한자 명시(IDE0040)가 경고로 걸려 있다.
- `Tools/Lint/Lint.csproj`는 검사 전용 프로젝트라 빌드에 쓰지 않는다. `Assets/01_Scripts/**/*.cs`를 `<Compile Include>`로 끌어와 검사한다. UnityEngine 참조가 없어도 스타일 경고는 정상적으로 보고된다.
- 검사 경로는 `.editorconfig`의 섹션 헤더(`[Assets/01_Scripts/**.cs]`)와 `Lint.csproj`의 Include 두 곳에 있다. 스크립트 폴더 이름을 바꾸면 둘 다 고친다. 어긋나면 검사가 아무 파일도 보지 않고 통과한다.

## 환경 메모

- Windows PowerShell 5.1의 `Get-Content`는 BOM 없는 UTF-8 파일(`Lint.csproj`, `.gitignore`의 한글 주석 등)을 CP949로 읽어 한글이 깨져 보인다. 파일이 손상된 것은 아니다. Read 도구를 쓰거나 `-Encoding UTF8`을 지정한다.
- `.husky/*`는 LF 줄바꿈을 유지해야 한다(`.gitattributes`).
- 아웃게임 코드(`Assets/01_Scripts/Outgame`, `Assets/01_Scripts/UI`)를 다룰 때는 `.claude/rules/outgame.md`를 읽는다.