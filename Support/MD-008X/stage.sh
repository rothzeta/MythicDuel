#!/usr/bin/env bash
set -euo pipefail

source_root=$(realpath "$1")
scratch=$(realpath "$2")
godot=$(realpath "$3")
exchange_scene=res://Exchange/FixtureExchange.tscn
default_scene=${4:-$exchange_scene}

# The supplied checkout and output directories are private and disposable.
test "$source_root" = "$scratch/source"
cd "$source_root"
mkdir "$scratch/export" "$scratch/sim"
export CustomAfterMicrosoftCommonTargets="$PWD/Support/MD-008X/Exchange.targets"
export RestoreSources="$scratch/feed" NuGetAudit=false UseSharedCompilation=false
dotnet --version
"$godot" --version
dotnet new sln --name MythicDuel.Godot --output MythicDuel.Godot --format sln
dotnet sln MythicDuel.Godot/MythicDuel.Godot.sln add MythicDuel.Godot/MythicDuel.Godot.csproj
dotnet restore MythicDuel.Godot/MythicDuel.Godot.csproj -m:1 -r linux-x64 \
    -p:SelfContained=true -p:Configuration=ExportRelease

# Select scenes in a private preset, leaving the source checkout's presets untouched.
python3 - "$default_scene" <<'PY'
import json
from pathlib import Path
import sys

exchange_scene = "res://Exchange/FixtureExchange.tscn"
scenes = ", ".join(json.dumps(scene) for scene in dict.fromkeys((sys.argv[1], exchange_scene)))
Path("MythicDuel.Godot/export_presets.cfg").write_text(f"""[preset.0]

name="MD-008X Linux Exchange"
platform="Linux"
runnable=true
dedicated_server=false
custom_features=""
export_filter="scenes"
export_files=PackedStringArray({scenes})
include_filter=""
exclude_filter=""
export_path=""
script_export_mode=2

[preset.0.options]

binary_format/embed_pck=false
binary_format/architecture="x86_64"
dotnet/include_scripts_content=false
dotnet/include_debug_symbols=false
dotnet/embed_build_outputs=false
""")
PY

editor=(unshare --user --map-root-user --net env GODOT_SILENCE_ROOT_WARNING=1 "$godot"
    --headless --lsp-port 0 --dap-port 0 --path MythicDuel.Godot)
timeout 120 "${editor[@]}" --import
timeout 180 "${editor[@]}" --export-release 'MD-008X Linux Exchange' "$scratch/export/fixture.x86_64"

managed=data_MythicDuel.Godot_linuxbsd_x86_64
export_root=$scratch/export
test -x "$export_root/fixture.x86_64"
test -s "$export_root/fixture.x86_64"
authority=(MythicDuel.App MythicDuel.Engine Raqia.Runtime Raqia.Runtime.Contracts Raqia.Kernel)
for file in fixture.pck "$managed"/{MythicDuel.Godot.dll,MythicDuel.Godot.deps.json,MythicDuel.Godot.runtimeconfig.json,GodotSharp.dll,libhostfxr.so,libhostpolicy.so,libcoreclr.so,System.Private.CoreLib.dll}; do
    test -s "$export_root/$file"
done
for assembly in "${authority[@]}"; do
    test -s "$export_root/$managed/$assembly.dll"
done
mkdir "$export_root/content"
cp -a content/fixture "$export_root/content/"
printf '[application]\nrun/main_scene="%s"\n' "$default_scene" > "$export_root/override.cfg"
cp -a "$export_root" "$scratch/relocated"
diff -qr "$export_root" "$scratch/relocated"
printf '[application]\nrun/main_scene="%s"\n' "$exchange_scene" > "$scratch/relocated/override.cfg"

dotnet publish MythicDuel.Engine.Sim/MythicDuel.Engine.Sim.csproj -m:1 \
    -c Release -r linux-x64 --self-contained -o "$scratch/sim"
for assembly in "${authority[@]}"; do
    test -s "$scratch/sim/$assembly.dll"
    install -m 0644 "$export_root/$managed/$assembly.dll" "$scratch/sim/$assembly.dll"
    cmp "$scratch/sim/$assembly.dll" "$scratch/relocated/$managed/$assembly.dll"
done
mkdir "$scratch/sim/content"
cp -a content/fixture "$scratch/sim/content/"
diff -qr "$scratch/sim/content/fixture" "$scratch/relocated/content/fixture"
