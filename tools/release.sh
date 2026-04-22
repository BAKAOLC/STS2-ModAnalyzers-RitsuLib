#!/usr/bin/env sh
set -e
ROOT=$(CDPATH= cd -- "$(dirname "$0")/.." && pwd)
cd "$ROOT"
SCRIPT="$(dirname "$0")/release_modanalyzers.py"
if command -v python3 >/dev/null 2>&1; then
  exec python3 "$SCRIPT" "$@"
else
  exec python "$SCRIPT" "$@"
fi
