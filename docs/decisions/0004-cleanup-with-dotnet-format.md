# 0004 — Code cleanup with dotnet format only

- Date: 2026-11-29
- Status: accepted (maintainer, 2026-11-29)

## Context

The original rules made JetBrains' ReSharper command-line tools (`dotnet jb cleanupcode`) mandatory. On 2026-11-29
`JetBrains.ReSharper.GlobalTools` 2026.3.0.2 installed as a local tool, and `jb cleanupcode` accepted a `.slnx`
solution, so no project-file or file-mask fallback would have been needed. However, its licence ("License Agreement for
ReSharper Command Line Tools" v1.3) is free of charge but proprietary, which conflicts with the rule that only free
and open-source tools are used.

## Decision

- Drop the ReSharper command-line tools. Cleanup is `dotnet format QMM.slnx --severity info` (MIT, part of the SDK).
  There is no `.config/dotnet-tools.json`, because no local tool is needed any more.
- The `.claude` PostToolUse hook formats each changed `.cs` file with `dotnet format ... --include <relative path>`.
  (`--include` ignores absolute paths, so the hook converts them to paths relative to the repository root.)
- CI runs `dotnet format --verify-no-changes --severity info`, then the cleanup (`dotnet format --severity info`) and
  `git diff --exit-code`.
- CLAUDE.md was updated in the same change.

## Consequences

- No ReSharper-only cleanups (for example its code reordering or its own naming fixes). The `.editorconfig` rules and
  the .NET analyzers are the whole standard.
- `--severity info` also fails on analyzer `info` diagnostics that format can't fix automatically (for example
  CA1822, "mark members as static"); those are fixed in code.
- `QMM.slnx.DotSettings` stays for Rider's team settings. If Rider's own cleanup ever disagrees with `dotnet format`,
  the setting goes there, never into `.editorconfig`, and `dotnet format` wins.
