#!/usr/bin/env bash
# Installs an optional pre-commit hook that rejects commits whose C# code dotnet format would still change.
set -euo pipefail
cd "$(dirname "$0")/.."
hooks_dir="$(git rev-parse --git-path hooks)"
mkdir -p "$hooks_dir"
cat > "$hooks_dir/pre-commit" <<'HOOK'
#!/usr/bin/env bash
# Installed by scripts/install-git-hooks. Remove this file to disable.
if git diff --cached --name-only --diff-filter=ACMR | grep -q '\.cs$'; then
  dotnet format QMM.slnx --verify-no-changes --severity info || {
    echo "pre-commit: run scripts/cleanup.sh and stage the changes." >&2
    exit 1
  }
fi
HOOK
chmod +x "$hooks_dir/pre-commit"
echo "Installed $hooks_dir/pre-commit"
