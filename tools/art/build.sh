#!/usr/bin/env bash
# ドット絵をすべて作り直して assets/pixel/ に書き出す
#   使い方: tools/art/build.sh [名前...]   例: tools/art/build.sh ship enemy_boss
#   事前に: python -m pip install -r tools/art/requirements.txt
# 環境変数 BLENDER（実行ファイル）と PY（python）で場所を変えられる
set -euo pipefail
cd "$(dirname "$0")"
BLENDER="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.3/blender.exe}"
PY="${PY:-python}"
WORK="${WORK:-$(mktemp -d)}"
mkdir -p "$WORK/raw" "$WORK/px"
# Blender は自分の起点で相対パスを解釈するため、必ず絶対パスで渡す
ABS="$(cd "$WORK" && { pwd -W 2>/dev/null || pwd; })"
"$BLENDER" -b --python-exit-code 1 -P blender_render.py -- "$ABS/raw" "$@" | grep -E "RENDERED|Error" || true
"$PY" pixelize.py "$ABS/raw" "$ABS/px" "$@"
ROOT="$(cd ../.. && { pwd -W 2>/dev/null || pwd; })"
"$PY" export_godot.py "$ABS/px" "$ROOT/assets/pixel"
# Blender を使わない絵（効果・クルー・UI）
"$PY" fx.py "$ROOT/assets/pixel/fx"
"$PY" status_icons.py
"$PY" crew.py "$ROOT/assets/pixel/crew"
"$PY" navigator.py "$ROOT/assets/pixel/navigator"
"$PY" ui.py "$ROOT"
# 出撃ムービー（色の表・煙・雲と、天井付きの船の立体モデル）
"$PY" launch.py "$ROOT/assets/launch"
"$BLENDER" -b --python-exit-code 1 -P launch_ship.py -- "$ROOT/assets/launch" | grep -E "RENDERED|Error" || true
