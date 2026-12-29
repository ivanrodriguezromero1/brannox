#!/usr/bin/env bash
set -euo pipefail

action="${1:-}"
case "$action" in
  "" | *[!a-z-]*) echo "unknown action: $action" >&2; exit 2 ;;
esac

script="$(cd "$(dirname "$0")" && pwd)/$action.ahk"
if [ ! -f "$script" ]; then
  echo "unknown action: $action" >&2
  exit 2
fi

shift
"$BRANNOX_AUTOHOTKEY" "$script" "$@" >/dev/null 2>&1 &
echo "started $action"
