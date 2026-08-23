#!/usr/bin/env bash
set -euo pipefail

project_dir="$(cd "$(dirname "$0")/.." && pwd)"
dist_dir="$project_dir/dist"

mkdir -p "$dist_dir"
gnome-extensions pack \
  --force \
  --out-dir="$dist_dir" \
  --extra-source=src \
  --extra-source=LICENSE \
  "$project_dir"

echo "Created $dist_dir/ubuntu-alt-tab-switcher@hyudryu.shell-extension.zip"
