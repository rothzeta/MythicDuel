#!/usr/bin/env bash
set -euo pipefail

# Run from the checkout root. Use one build for the control and all fresh processes.
repo="$PWD"
project="Support/MD-007D/FixtureDefenseCheck.csproj"
run="$(mktemp -d /tmp/md-007d.XXXXXXXX)"
dotnet="$(realpath "$(command -v dotnet)")"
printf 'run=%s\n' "$run"
mkdir -p "$run"/{parent-package,child-package,work,saves,build}
cp -R content/fixture/. "$run/parent-package/"
cp -R content/fixture/. "$run/child-package/"

"$dotnet" build "$project" -m:1 --artifacts-path "$run/build" | tee "$run/build.txt"
check="$run/build/bin/FixtureDefenseCheck/debug/FixtureDefenseCheck.dll"
{
    printf 'parent cwd=%q argv=' "$run/work"
    printf '%q ' "$dotnet" "$check" verify "$run/parent-package" "$run/child-package" "$run/work" "$run/saves"
    printf '\n'
} | tee "$run/trace.txt"
set +e
(
    cd "$run/work" || exit
    "$dotnet" "$check" verify "$dotnet" "$run/parent-package" "$run/child-package" "$run/work" "$run/saves"
) 2>&1 | tee -a "$run/trace.txt"
result=${PIPESTATUS[0]}
set -e
printf 'parent exit=%s run=%s source=%s\n' "$result" "$run" "$(git -C "$repo" rev-parse HEAD)" | tee -a "$run/trace.txt"
exit "$result"
