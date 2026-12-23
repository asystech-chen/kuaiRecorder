#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
exec third_party/asys-common/scripts/package-winforms.sh asysmic AsysMic.csproj installer.nsi "$@"
