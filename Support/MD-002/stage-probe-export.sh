#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 1 || ! -f $1 || ! -x $1 ]]; then
    printf 'Usage: %s <exported-probe-executable>\n' "$0" >&2
    exit 2
fi

support_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
executable=$(realpath -- "$1")
install_dir=$(dirname -- "$executable")
executable_name=$(basename -- "$executable")
managed_dir="$install_dir/data_MythicDuel.Godot_linuxbsd_x86_64"
package_dir="$install_dir/content/fixture"
startup_config="$install_dir/override.cfg"

if [[ ! -f "$install_dir/${executable_name%.*}.pck" ||
    ! -f "$managed_dir/MythicDuel.Godot.dll" || ! -f "$managed_dir/libhostfxr.so" ]]; then
    printf 'Expected the PCK and self-contained Linux .NET payload beside %s\n' "$executable" >&2
    exit 1
fi

if [[ -e $startup_config || -L $startup_config ]]; then
    printf 'Startup configuration already exists at %s\n' "$startup_config" >&2
    exit 1
fi

mkdir -p -- "$install_dir/content"
mkdir -- "$package_dir"
cp -R -- "$support_dir/ProbePackage/." "$package_dir/"

set -o noclobber
cat > "$startup_config" <<'EOF'
[application]

run/main_scene="res://Probe/Probe.tscn"
EOF
printf 'Staged %s and %s\n' "$package_dir/package.json" "$startup_config"
