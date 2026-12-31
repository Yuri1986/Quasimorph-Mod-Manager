# 0021 — Unused usings fail the build

- Date: 2026-12-12
- Status: decided by the maintainer (2026-12-12)

## Context

CLAUDE.md asks for `EnforceCodeStyleInBuild`, `TreatWarningsAsErrors` and `GenerateDocumentationFile` so that IDE0005
(unnecessary using directive) is checked by the build. It wasn't: the `.editorconfig` that `dotnet new editorconfig`
creates gives IDE0005 no severity, so the rule keeps its built-in severity, `hidden`. The build reports only rules at
`warning` or `error` (and `suggestion` as messages), so a hidden rule never shows, and `dotnet format --severity info`
skips it too. Unused usings had piled up in 63 test files.

## Decision

- One repository-wide global analyzer config, `.globalconfig` at the repository root, sets
  `dotnet_diagnostic.IDE0005.severity = warning`. `TreatWarningsAsErrors` turns that into a build error in every
  project of the solution, src and tests alike.
- The compiler finds the file on its own: the .NET SDK (Roslyn's `Microsoft.Managed.Core.targets`) adds a file named
  `.globalconfig` from every folder above a project's sources to `GlobalAnalyzerConfigFiles`, the same mechanism that
  picks up `src/QMM.Core/.globalconfig` and `src/QMM.Platform/.globalconfig` for CA2007 (ADR 0016). No project or
  `Directory.Build.props` change is needed, and the global configs combine because they set different rules.
- The `.editorconfig` stays unchanged, as CLAUDE.md requires.
- Every unused using the build then reported was removed (all in test projects).

## Why

- The rule CLAUDE.md already describes now actually holds, in the local build and in CI, without depending on someone
  running a cleanup.
- A single file at the root covers every current and future project without per-project wiring.
- `dotnet format --verify-no-changes --severity info` now also reports and fixes IDE0005, so the cleanup scripts and
  the `.claude` hook remove unused usings as part of their normal run.

## Consequences

- A leftover using after a refactoring fails the build with IDE0005; `dotnet format QMM.slnx --severity info` (or the
  `.claude` hook) removes it.
- IDE0005 needs `GenerateDocumentationFile=true` to be reported in the build; `Directory.Build.props` keeps it.
