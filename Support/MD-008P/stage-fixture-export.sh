#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 1 || ! -f $1 || ! -x $1 ]]; then
    printf 'Usage: %s <exported-fixture-executable>\n' "$0" >&2
    exit 2
fi

root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)
executable=$(realpath -- "$1")
install=$(dirname -- "$executable")
stem=$(basename -- "$executable")
managed="$install/data_MythicDuel.Godot_linuxbsd_x86_64"
package="$install/content/fixture"
startup="$install/override.cfg"
required=(
    "$executable"
    "$install/${stem%.*}.pck"
    "$managed/MythicDuel.Godot.dll"
    "$managed/MythicDuel.Godot.deps.json"
    "$managed/MythicDuel.Godot.runtimeconfig.json"
    "$managed/GodotSharp.dll"
    "$managed/libhostfxr.so"
    "$managed/libhostpolicy.so"
    "$managed/libcoreclr.so"
    "$managed/System.Private.CoreLib.dll"
    "$managed/MythicDuel.App.dll"
    "$managed/MythicDuel.Engine.dll"
    "$managed/Raqia.Runtime.dll"
    "$managed/Raqia.Runtime.Contracts.dll"
    "$managed/Raqia.Kernel.dll"
    "$root/content/fixture/package.json"
    "$root/content/fixture/duel.json"
)

missing=0
for file in "${required[@]}"; do
    if [[ ! -s $file ]]; then
        printf 'Missing or empty: %s\n' "$file" >&2
        missing=1
    fi
done
if (( missing )); then
    exit 1
fi

python3 - "$managed" <<'PYTHON'
import json
from pathlib import Path
import sys

managed = Path(sys.argv[1])
deps = json.loads((managed / "MythicDuel.Godot.deps.json").read_text())
target = deps["runtimeTarget"]["name"]
if not target.endswith("/linux-x64"):
    sys.exit(f"Expected a Linux x64 dependency target, got {target}")

missing = []
for library in deps["targets"][target].values():
    for section in ("runtime", "native", "resources", "runtimeTargets"):
        for asset, metadata in library.get(section, {}).items():
            relative = Path(asset)
            flattened = Path(metadata.get("locale", "")) / relative.name
            if not any(p.is_file() and p.stat().st_size for p in
                       (managed / relative, managed / flattened)):
                missing.append(asset)
if missing:
    sys.exit("Missing or empty managed assets:\n" + "\n".join(sorted(missing)))
PYTHON

if [[ -e $startup || -L $startup || -e $package || -L $package ]]; then
    printf 'Expected a fresh stage without a package or startup override at %s\n' "$install" >&2
    exit 1
fi

mkdir -p -- "$install/content"
cp -a -- "$root/content/fixture" "$package"
set -o noclobber
cat > "$startup" <<'CONFIG'
[application]

run/main_scene="res://FixtureLive/FixtureLive.tscn"
CONFIG
printf 'Staged %s and %s\n' "$package/package.json" "$startup"
