#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

if ! command -v dotnet >/dev/null 2>&1; then
  if [ -x "$HOME/.dotnet/dotnet" ]; then
    export PATH="$HOME/.dotnet:$PATH"
  fi
fi

if ! command -v dotnet >/dev/null 2>&1; then
  echo "dotnet is required. Install .NET 8 SDK first."
  exit 1
fi

if command -v colima >/dev/null 2>&1; then
  "$ROOT_DIR/scripts/start_sql_edge.sh"
else
  echo "colima not found. Ensure your SQL Server container is running on localhost:1433."
fi

dotnet restore PAS.sln
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5145 dotnet run --project PAS.Web
