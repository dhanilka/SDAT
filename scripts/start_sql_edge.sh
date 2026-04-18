#!/usr/bin/env bash
set -euo pipefail

CONTAINER_NAME="pas-sql-edge"
IMAGE="mcr.microsoft.com/azure-sql-edge:latest"
PASSWORD="${MSSQL_SA_PASSWORD:-YourStrong!Passw0rd}"

if ! command -v colima >/dev/null 2>&1; then
  echo "colima is required. Install with: brew install colima docker"
  exit 1
fi

if ! colima status >/dev/null 2>&1; then
  echo "Starting colima..."
  colima start --cpu 4 --memory 8 --disk 40
fi

if docker ps -a --format '{{.Names}}' | grep -qx "$CONTAINER_NAME"; then
  if [ "$(docker inspect -f '{{.State.Running}}' "$CONTAINER_NAME")" = "true" ]; then
    echo "SQL Edge container '$CONTAINER_NAME' is already running."
    exit 0
  fi
  echo "Starting existing container '$CONTAINER_NAME'..."
  docker start "$CONTAINER_NAME" >/dev/null
  echo "Started '$CONTAINER_NAME'."
  exit 0
fi

echo "Creating SQL Edge container '$CONTAINER_NAME'..."
docker run --platform linux/arm64 \
  -e ACCEPT_EULA=1 \
  -e MSSQL_PID=Developer \
  -e MSSQL_SA_PASSWORD="$PASSWORD" \
  -p 1433:1433 \
  --name "$CONTAINER_NAME" \
  -d "$IMAGE" >/dev/null

echo "SQL Edge container '$CONTAINER_NAME' is running on localhost:1433"
