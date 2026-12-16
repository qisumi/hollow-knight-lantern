#!/bin/bash
set -euo pipefail
m="$HOME/Library/Application Support/Steam/steamapps/common/Hollow Knight/hollow_knight.app/Contents/Resources/Data/Managed"
cd "$(dirname "$0")"
if [[ -z "${DOTNET_ROOT:-}" ]]; then
    sdk="$(dotnet --list-sdks | sed -n 's|.*\[\(.*\)/sdk\]$|\1|p' | tail -1)"
else
    sdk="$DOTNET_ROOT"
fi
compiler="$(find "$sdk/sdk" -name csc.dll | sort | tail -1)"
export DOTNET_CLI_HOME="${TMPDIR:-/tmp}" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
refs=()
for a in mscorlib netstandard System System.Core Assembly-CSharp Assembly-CSharp-firstpass UnityEngine UnityEngine.CoreModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule UnityEngine.InputLegacyModule UnityEngine.ImageConversionModule UnityEngine.ScreenCaptureModule UnityEngine.Physics2DModule Unity.InputSystem UnityEngine.UIModule UnityEngine.UI UnityEngine.AnimationModule UnityEngine.TextCoreTextEngineModule UnityEngine.SharedInternalsModule Newtonsoft.Json TeamCherry.SharedUtils PlayMaker; do refs+=("-r:$m/$a.dll"); done
resources=()
for f in data/*.tsv art/*.png; do resources+=("-resource:$f,${f##*/}");done
"$sdk/dotnet" "$compiler" -nologo -noconfig -nostdlib -target:library -optimize+ -langversion:latest -deterministic -out:Lantern.dll "${refs[@]}" "${resources[@]}" ./*.cs
shasum -a 256 Lantern.dll
