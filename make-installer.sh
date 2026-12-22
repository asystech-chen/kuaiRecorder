#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")"
if [ ! -f build/asysmic.exe ]; then
    echo "build/asysmic.exe 不存在，请先运行 ./build.sh" >&2
    exit 1
fi
if ! command -v makensis >/dev/null 2>&1; then
    echo "未找到 makensis，请先安装 NSIS" >&2
    exit 1
fi
mkdir -p dist
makensis -V2 installer.nsi
echo
ls -lh dist/asysmic-*-setup.exe
