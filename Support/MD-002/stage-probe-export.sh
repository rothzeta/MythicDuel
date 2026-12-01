#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 1 || ! -f $1 || ! -x $1 ]]; then
    printf 'Usage: %s <exported-probe-executable>\n' "$0" >&2
    exit 2
fi

support_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
install_dir=$(dirname -- "$(realpath -- "$1")")
package_dir="$install_dir/content/fixture"

mkdir -p -- "$install_dir/content"
mkdir -- "$package_dir"
cp -R -- "$support_dir/ProbePackage/." "$package_dir/"
printf 'Staged %s\n' "$package_dir/package.json"
