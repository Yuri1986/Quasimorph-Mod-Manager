#!/bin/bash
# SessionStart hook for Claude Code cloud sessions only (ADR 0018): installs the
# CodeGraph CLI and builds or refreshes the code graph index, so cloud sessions get
# the same code navigation as local ones. Local machines install CodeGraph by hand.
set -euo pipefail

if [ "${CLAUDE_CODE_REMOTE:-}" != "true" ]; then
  exit 0
fi

# Bump this to move cloud sessions to a newer CodeGraph.
codegraph_version="1.6.7"
export CODEGRAPH_TELEMETRY=0

cd "${CLAUDE_PROJECT_DIR:-.}"

if ! command -v npm >/dev/null 2>&1; then
  echo "session-start: npm not found, skipping CodeGraph" >&2
  exit 0
fi

installed="$(codegraph --version 2>/dev/null || true)"
if [ "$installed" != "$codegraph_version" ]; then
  npm install --global --no-fund --no-audit "@colbymchenry/codegraph@${codegraph_version}" >&2
fi

# The index is git-ignored, so a fresh checkout has none; an existing one only syncs.
if [ -f .codegraph/codegraph.db ]; then
  codegraph sync >&2
else
  codegraph init --yes >&2
fi
