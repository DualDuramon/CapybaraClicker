#!/bin/bash
# Stop 훅: 4.Domain 폴더의 파일을 고쳤다면 컴파일하고 EditMode 테스트를 돌려, 실패하면 종료 코드 2로 멈춤을 막는다.
# jq 같은 별도 도구 없이 grep과 awk만 쓴다.

# 1단계: stdin의 훅 입력에서 stop_hook_active가 true이면 같은 실패로 계속 막히지 않도록 바로 끝낸다.
input=$(cat)
if printf '%s' "$input" | grep -Eq '"stop_hook_active"[[:space:]]*:[[:space:]]*true'; then
    exit 0
fi

# 2단계: 프로젝트 루트로 이동한다. 실패하면 검사할 수 없으니 끝낸다.
cd "${CLAUDE_PROJECT_DIR:-$(dirname "$0")/../..}" || exit 0

# 3단계: 커밋하지 않은 변경(새 파일 포함)에 Assets/01_Scripts 아래 4.Domain 폴더의 파일이 없으면 아무것도 하지 않고 끝낸다.
domain_changes=$(git -c core.quotepath=false status --porcelain --untracked-files=all 2>/dev/null | grep -E 'Assets/01_Scripts/(.*/)?4\.Domain/')
if [ -z "$domain_changes" ]; then
    exit 0
fi

reminder="테스트를 고치지 말고 어떤 테스트가 왜 실패했는지 알린다."

# 4단계: 컴파일한다. 컴파일 오류가 있거나 에디터에 연결하지 못하면 종료 코드 2로 끝낸다.
compile_output=$(unity recompile --json --no-banner 2>&1)
compile_code=$?
if [ "$compile_code" -ne 0 ] || printf '%s' "$compile_output" | grep -Eq '"(failed|compilationFailed)":[[:space:]]*true|"success":[[:space:]]*false'; then
    {
        echo "컴파일하지 못했다. 컴파일 오류가 있거나 Unity 에디터에 연결되지 않았다."
        printf '%s\n' "$compile_output" | head -n 40
        echo "$reminder"
    } >&2
    exit 2
fi

# 5단계: EditMode 테스트를 돌린다.
test_output=$(unity command "test run" --mode editor --timeout 600 --json --no-banner 2>&1 | tr -d '\r')
test_code=${PIPESTATUS[0]}

# 6단계: 결과에서 Failed인 테스트의 이름과 메시지를 뽑는다. (결과 JSON은 키 하나가 한 줄이다.)
failed_tests=$(printf '%s\n' "$test_output" | awk '
    /^[[:space:]]*"fullName":/ { name = $0; sub(/^[^:]*: *"/, "", name); sub(/",? *$/, "", name) }
    /^[[:space:]]*"status":/   { status = $0; sub(/^[^:]*: *"/, "", status); sub(/".*$/, "", status) }
    /^[[:space:]]*"message":/  {
        if (status == "Failed") {
            message = $0; sub(/^[^:]*: */, "", message); sub(/,? *$/, "", message)
            print "- " name ": " message
        }
    }')

# 7단계: 테스트 실행 자체가 실패했거나 실패한 테스트가 있으면 종료 코드 2로 끝낸다.
if [ -n "$failed_tests" ]; then
    {
        echo "EditMode 테스트가 실패했다."
        echo "$failed_tests"
        echo "$reminder"
    } >&2
    exit 2
fi

if [ "$test_code" -ne 0 ] || printf '%s' "$test_output" | grep -Eq '"success":[[:space:]]*false'; then
    {
        echo "EditMode 테스트를 실행하지 못했다."
        printf '%s\n' "$test_output" | head -n 40
        echo "$reminder"
    } >&2
    exit 2
fi

# 8단계: 모두 통과했다.
exit 0
