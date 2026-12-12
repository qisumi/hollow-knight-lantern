#!/bin/bash
# Always resolve global.json in the repository, including from Finder and IDEs.
set -euo pipefail
cd "$(dirname "$0")/.."
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false
export DOTNET_CLI_HOME="$PWD/.tools/home" NUGET_PACKAGES="$PWD/.tools/packages"
if [[ -x "$PWD/.tools/dotnet/dotnet" ]]; then
    export DOTNET_ROOT="$PWD/.tools/dotnet"
fi
if [[ -n "${DOTNET_ROOT:-}" && -x "$DOTNET_ROOT/dotnet" ]]; then
    exec "$DOTNET_ROOT/dotnet" "$@"
fi
if command -v dotnet >/dev/null; then
    exec dotnet "$@"
fi
echo "未找到 .NET SDK，请先运行 make sdk。" >&2
exit 1
