#!/usr/bin/env bash
set -euo pipefail

source_root=$(realpath "$1")
scratch=$(realpath "$2")
godot=$(realpath "$3")
test "$source_root" = "$scratch/source"

bash "$source_root/Support/MD-008X/stage.sh" "$source_root" "$scratch" "$godot" \
    res://FixtureLive/FixtureLive.tscn

mv -T --no-clobber "$scratch/relocated" "$scratch/exchange"
test ! -e "$scratch/relocated"
test ! -e "$scratch/play"
cp -a "$scratch/export" "$scratch/play"
diff -qr "$scratch/export" "$scratch/play"

cd "$source_root"
mkdir "$scratch/headless"
export RestoreSources="$scratch/feed" NuGetAudit=false UseSharedCompilation=false
authority=(MythicDuel.App MythicDuel.Engine Raqia.Runtime Raqia.Runtime.Contracts Raqia.Kernel)
projects=(Support/MD-007T/FixtureWorkload.csproj Support/MD-007D/FixtureDefenseCheck.csproj)
for project in "${projects[@]}"; do
    name=$(basename "$project" .csproj)
    stage="$scratch/headless/$name"
    dotnet publish "$project" -m:1 -c Release -r linux-x64 --self-contained -o "$stage"
    for assembly in "${authority[@]}"; do
        install -m 0644 "$scratch/sim/$assembly.dll" "$stage/$assembly.dll"
        cmp "$scratch/sim/$assembly.dll" "$stage/$assembly.dll"
    done
done
