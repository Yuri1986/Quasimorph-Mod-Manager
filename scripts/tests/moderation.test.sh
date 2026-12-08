#!/usr/bin/env bash
# Tests scripts/ci/moderation (the moderation workflow's rules, ADR 0020). Run: scripts/tests/moderation.test.sh
set -euo pipefail

node --test "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/moderation.test.js"
