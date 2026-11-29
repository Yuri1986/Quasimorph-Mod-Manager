#!/usr/bin/env bash
# PostToolUse hook: runs dotnet format on the .cs file that Claude just edited or wrote.
# Input: the hook JSON on stdin (tool_input.file_path). Non-.cs files are ignored.
set -euo pipefail

input="$(cat)"
file="$(printf '%s' "$input" | sed -n 's/.*"file_path"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' | head -n 1)"
file="${file//\\\\/\/}"

case "$file" in
  *.cs) ;;
  *) exit 0 ;;
esac

root="${CLAUDE_PROJECT_DIR:-$(git rev-parse --show-toplevel)}"
root="${root//\\//}"
[ -f "$file" ] || exit 0

# dotnet format's --include only honours paths relative to the solution folder.
relative="${file#"$root"/}"

cd "$root"
if ! output="$(dotnet format QMM.slnx --severity info --include "$relative" 2>&1)"; then
  printf 'dotnet format failed for %s:\n%s\n' "$relative" "$output" >&2
  exit 2
fi
