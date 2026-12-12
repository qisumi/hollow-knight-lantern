#!/bin/bash
# Local SDK only. SHA-512 values from the .NET 8 release metadata.
set -euo pipefail
cd "$(dirname "$0")/.."
version=8.0.428
target=.tools/dotnet
if [[ -x "$target/dotnet" && -f "$target/sdk/$version/dotnet.dll" ]]; then
    echo "项目已配备 .NET SDK $version"
    exit 0
fi
if [[ -e "$target" || -L "$target" ]]; then
    echo "现有 $target 不完整或版本不同，已停止以免覆盖。" >&2
    exit 1
fi
case "$(uname -sm)" in
  "Darwin arm64")
    rid=osx-arm64
    sha=c2930ce6363417165142e5610992df1430b1cf93f4b5ac31027da611a6bc089a73e7062eed0200be3e4a32db893a92c86fc27816a53521e5b041aafba0aa1215 ;;
  "Darwin x86_64")
    rid=osx-x64
    sha=273bfca1f5b5019d4dbec47dce3543ebe825510934e2fb86f5433ca32e0690a824261d1e561a9d3140b8f806048dc1a280c979058de0a966c1acc672abf7c0bb ;;
  *) echo "SDK 脚本只支持 macOS。" >&2; exit 1 ;;
esac
mkdir -p .tools
tmp="$(mktemp -d .tools/sdk.XXXXXXXX)"
trap 'rm -rf -- "$tmp"' EXIT
curl -fSL --retry 2 -o "$tmp/sdk.tgz" "https://builds.dotnet.microsoft.com/dotnet/Sdk/$version/dotnet-sdk-$version-$rid.tar.gz"
echo "$sha  $tmp/sdk.tgz" | shasum -a 512 -c -
mkdir "$tmp/sdk"
tar -xzf "$tmp/sdk.tgz" -C "$tmp/sdk"
mv "$tmp/sdk" "$target"
