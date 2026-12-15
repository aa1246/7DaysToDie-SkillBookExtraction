#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
tool=${GAME_BUILD_TOOLS:-"$PWD/../../minimap-work/.tool"}
tool="$(cd "$tool" && pwd)"
sdk="$tool/sdk"
md="$tool/game/7DaysToDieServer_Data/Managed"
refs=()
for dll in "$sdk"/packs/NETStandard.Library.Ref/*/ref/netstandard2.1/*.dll "$md"/Assembly-CSharp.dll "$md"/UnityEngine.CoreModule.dll "$tool"/game/Mods/0_TFP_Harmony/0Harmony.dll; do
  refs+=("-r:$dll")
done
"$sdk/dotnet" "$sdk/sdk/8.0.413/Roslyn/bincore/csc.dll" -nologo -nostdlib+ -optimize+ -deterministic+ -langversion:latest -target:library "${refs[@]}" -out:SkillBookExtraction/SkillBookExtraction.dll code/*.cs
