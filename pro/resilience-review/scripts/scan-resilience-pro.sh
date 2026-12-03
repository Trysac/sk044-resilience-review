#!/bin/sh
set -eu

if [ "$#" -ne 1 ] || [ -z "$1" ]; then
    echo "usage: scan-resilience-pro.sh <path>" >&2
    exit 2
fi

target="$1"
if [ ! -e "$target" ]; then
    echo "error: path does not exist: $target" >&2
    exit 2
fi

script_dir=$(dirname "$0")
awk_file="$script_dir/scan-rules-pro.awk"

found=0

scan_one() {
    file="$1"
    if ! awk -f "$awk_file" "$file"; then
        found=1
    fi
}

if [ -f "$target" ]; then
    scan_one "$target"
elif [ -d "$target" ]; then
    for file in $(find "$target" -type f \( -name "*.cs" -o -name "*.java" -o -name "*.kt" -o -name "*.go" \) | sort); do
        scan_one "$file"
    done
else
    echo "error: unsupported target: $target" >&2
    exit 2
fi

if [ "$found" -ne 0 ]; then
    exit 1
fi
exit 0
