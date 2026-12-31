# 0018 — CodeGraph for code navigation in Claude Code sessions

- Date: 2026-12-07
- Status: requested by the maintainer on 2026-12-07; accepted when the maintainer merges it

## Context

The solution has grown to about 1,800 C# files. Claude Code sessions find classes, callers and implementations with
grep and by reading files, which costs time and tokens and misses calls through interfaces and DI. The maintainer asked for
CodeGraph (https://github.com/colbymchenry/codegraph).

## Decision

- Use **CodeGraph** (MIT, free, local only, no API key). It parses C# with tree-sitter into a SQLite graph in
  `.codegraph/` and serves it over MCP (`codegraph_explore`) and its CLI (`callers`, `callees`, `implementations`,
  `impact`, `affected`). Checked on this repository: 1,735 C# files, about 20,000 symbols, indexed in under 10 s;
  `codegraph implementations IModSource` lists the three implementers.
- **Committed, machine-agnostic wiring:** `.mcp.json` starts `codegraph serve --mcp` from `PATH`;
  `.claude/settings.json` allows `mcp__codegraph__*` and `codegraph` commands, enables the server, sets
  `CODEGRAPH_TELEMETRY=0`, and runs `codegraph prompt-hook` on `UserPromptSubmit` (it adds graph context to structural
  prompts); `.claude/CLAUDE.md` holds the usage note that `codegraph install` writes, between its markers.
- **Not committed:** the index. `.codegraph/` is git-ignored; each machine and worktree runs `codegraph init` once.
- The hook runs `codegraph` or, on Windows under Git Bash, `codegraph.cmd`, and exits 0 when neither is installed, so
  contributors without CodeGraph see no errors. The MCP server simply fails to start there.
- **Cloud sessions** (amended 2026-12-07, the maintainer): a `SessionStart` hook (`.claude/hooks/session-start.sh`) runs only
  when `CLAUDE_CODE_REMOTE=true`. It installs the pinned CodeGraph version with npm when missing, then runs
  `codegraph init` (no index yet) or `codegraph sync`. Measured: about 14 s on a fresh container, under 1 s when the
  container already has it. It runs synchronously, so the first prompt waits for it.

## Consequences

- Cloud sessions move to a newer CodeGraph only when `codegraph_version` in the hook is bumped.
- On a brand-new cloud container the MCP server may start before the hook has installed the CLI; that session still
  has the `codegraph` CLI, and later sessions on the cached container get the MCP tool too.
- One manual step per machine (install the CLI) and per worktree (`codegraph init`).
- Telemetry is off for everyone working in the repository; remove the `env` entry to allow CodeGraph's anonymous
  usage statistics.
- `codegraph install --refresh` (run by `codegraph upgrade`) may rewrite `.claude/CLAUDE.md` between its markers;
  review that diff like any other change.
- Not used in CI: no workflow needs it.
