#!/usr/bin/env bash
# Starts the API (Development), runs the documented scenarios with curl and prints the REAL responses.
# Tokens are redacted in the output. Requires scripts/dev-secrets.sh to have been run with the same passwords.
# Usage: scripts/demo-api.sh [adminPassword] [viewerPassword]
set -uo pipefail
cd "$(dirname "$0")/.."
ADMIN_PW="${1:-Admin#Demo1}"; VIEWER_PW="${2:-Viewer#Demo1}"
B=http://localhost:5295
LOG=$(mktemp)
rm -f src/EmployeeApp.Api/employeeapp.db*
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/EmployeeApp.Api --no-launch-profile --urls $B >"$LOG" 2>&1 &
PID=$!
trap 'kill $PID 2>/dev/null; pkill -f "EmployeeApp.Api" 2>/dev/null; rm -f "$LOG"' EXIT
for _ in $(seq 1 60); do curl -fs $B/health >/dev/null 2>&1 && break; sleep 0.5; done

login() { curl -s -X POST $B/api/auth/login -H 'Content-Type: application/json' -d "{\"username\":\"$1\",\"password\":\"$2\"}" | python3 -c "import sys,json;print(json.load(sys.stdin)['accessToken'])"; }
AT=$(login admin "$ADMIN_PW"); VT=$(login viewer "$VIEWER_PW")

# show "title" "command as displayed (tokens redacted)" curl-args...
show() {
  local title="$1" display="$2"; shift 2
  echo; echo "### $title"; echo "\$ $display"
  curl -s -i "$@" | python3 -c '
import sys
raw = sys.stdin.buffer.read().decode("utf-8", "replace").replace("\r\n", "\n")
head, _, body = raw.partition("\n\n")
lines = head.split("\n")
print(lines[0])
for l in lines[1:]:
    if l.split(":")[0].lower() in ("content-type", "location", "www-authenticate", "x-correlation-id"): print(l)
if body.strip(): print(); print(body.strip()[:700])
'
}

show "1) AUTHORIZED - viewer reads (200)" "curl '$B/api/employees?pageSize=2&sortBy=Salary&descending=true' -H 'Authorization: Bearer <viewer-token>'" "$B/api/employees?pageSize=2&sortBy=Salary&descending=true" -H "Authorization: Bearer $VT"
show "2) UNAUTHENTICATED - no token (401)" "curl $B/api/employees" "$B/api/employees"
show "3) FORBIDDEN - viewer tries to delete (403)" "curl -X DELETE $B/api/employees/1 -H 'Authorization: Bearer <viewer-token>'" -X DELETE "$B/api/employees/1" -H "Authorization: Bearer $VT"
show "4) ADMIN creates employee (201 + Location)" "curl -X POST $B/api/employees -H 'Authorization: Bearer <admin-token>' -d '{...Asha Rao...}'" -X POST "$B/api/employees" -H "Authorization: Bearer $AT" -H 'Content-Type: application/json' -d '{"fullName":"Asha Rao","email":"asha.rao@example.com","jobTitle":"Software Engineer","salary":70000,"hireDate":"2025-03-01","departmentId":1}'
show "5) VALIDATION - every field error at once (400)" "curl -X POST $B/api/employees -H 'Authorization: Bearer <admin-token>' -d '{\"fullName\":\"\",\"email\":\"nope\",...}'" -X POST "$B/api/employees" -H "Authorization: Bearer $AT" -H 'Content-Type: application/json' -d '{"fullName":"","email":"nope","jobTitle":"","salary":-1,"hireDate":"2999-01-01","departmentId":1}'
show "6) CONFLICT - duplicate email (409)" "curl -X POST $B/api/employees ... -d '{...arun@example.com...}'" -X POST "$B/api/employees" -H "Authorization: Bearer $AT" -H 'Content-Type: application/json' -d '{"fullName":"Dup","email":"arun@example.com","jobTitle":"Y","salary":1,"hireDate":"2024-01-01","departmentId":1}'
show "7) NOT FOUND (404)" "curl $B/api/employees/9999 -H 'Authorization: Bearer <viewer-token>'" "$B/api/employees/9999" -H "Authorization: Bearer $VT"
show "8) ADMIN deletes (204)" "curl -X DELETE $B/api/employees/11 -H 'Authorization: Bearer <admin-token>'" -X DELETE "$B/api/employees/11" -H "Authorization: Bearer $AT"
show "9) BAD LOGIN (401)" "curl -X POST $B/api/auth/login -d '{\"username\":\"admin\",\"password\":\"wrong\"}'" -X POST "$B/api/auth/login" -H 'Content-Type: application/json' -d '{"username":"admin","password":"wrong"}'
show "10) DI lifetimes - anonymous (200)" "curl $B/api/diagnostics/lifetimes" "$B/api/diagnostics/lifetimes"

echo; echo "### SQL EF Core generated for request 1 (filter/sort/page run in the database; values are parameters)"
python3 - "$LOG" <<'PY'
import re, sys
text = open(sys.argv[1]).read()
blocks = re.split(r"info: Microsoft\.EntityFrameworkCore\.Database\.Command\[20101\]\n", text)[1:]
shown = 0
for b in blocks:
    sql = b.split("\ninfo:")[0].split("\nwarn:")[0]
    if "LIMIT" in sql or ("COUNT(*)" in sql and "Employees" in sql and "sqlite_master" not in sql):
        print(re.sub(r"^\s{6}", "", sql, flags=re.M).rstrip()); print(); shown += 1
    if shown == 2: break
PY
echo "### Request/response log lines written by RequestLoggingMiddleware (metadata only - no bodies, no tokens):"
grep "RequestLoggingMiddleware" -A1 "$LOG" | grep "HTTP " | sed -E 's/^ +//' | head -12
