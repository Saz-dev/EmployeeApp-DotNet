#!/usr/bin/env bash
# Sets LOCAL DEVELOPMENT secrets for the API in the user-secrets store (outside the repo, never committed).
# Usage: scripts/dev-secrets.sh [adminPassword] [viewerPassword]
set -euo pipefail
cd "$(dirname "$0")/.."
API=src/EmployeeApp.Api
ADMIN_PW="${1:-Admin#Demo1}"
VIEWER_PW="${2:-Viewer#Demo1}"
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)" -p "$API" >/dev/null
dotnet user-secrets set "DemoUsers:AdminPassword" "$ADMIN_PW" -p "$API" >/dev/null
dotnet user-secrets set "DemoUsers:ViewerPassword" "$VIEWER_PW" -p "$API" >/dev/null
echo "User-secrets configured: Jwt:Key (random), admin / viewer demo passwords."
dotnet user-secrets list -p "$API" | sed -E 's/(Key|Password) = .*/\1 = ****/'
