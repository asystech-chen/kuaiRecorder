#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")"
DOTNET="${DOTNET:-$HOME/.dotnet/dotnet}"
if [ ! -x "$DOTNET" ]; then
    DOTNET=dotnet
fi

echo "== 构建 Windows exe =="
"$DOTNET" build KuaiRecorder.csproj -c Release -o build

echo
ls -lh build/KuaiRecorder.exe
