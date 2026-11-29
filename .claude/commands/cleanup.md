---
description: Format the whole solution with dotnet format and show what changed
---
Run the repository cleanup and report the result.

1. Run `scripts/cleanup.sh` (or `pwsh -NoProfile -File scripts/cleanup.ps1` on Windows without bash).
2. Run `dotnet format QMM.slnx --verify-no-changes --severity info`. It must pass; analyzer `info` diagnostics that
   format can't fix (for example CA1822) have to be fixed in the code.
3. Show `git diff --stat`. If files changed, list them and say whether the changes are formatting only.

Never edit `.editorconfig` to make this pass.
