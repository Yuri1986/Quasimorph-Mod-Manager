# 0003 — TUnit, with a custom Avalonia headless helper

- Date: 2026-11-29
- Status: accepted

## Context

CLAUDE.md requires TUnit (on Microsoft.Testing.Platform) for all tests. Avalonia ships headless test adapters only for
xUnit and NUnit; there is no `Avalonia.Headless.TUnit` package (checked on NuGet, 2026-11-29).

## Decision

- All seven test projects use TUnit 1.88.0. `global.json` selects the Microsoft.Testing.Platform runner for `dotnet test`.
- `QMM.Tests.Common/Headless/HeadlessSession` wraps `HeadlessUnitTestSession`. It is a TUnit fixture shared once per
  assembly (`[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]`), started in `InitializeAsync`, and
  every UI interaction runs on its UI thread through `Dispatch(...)`. Using a TUnit-managed fixture instead of a static
  singleton keeps the "no static state" rule.
- The headless app (`HeadlessTestApp`) uses Skia rendering (`UseHeadlessDrawing = false`) and the Inter font, so golden
  screenshots can be added later with consistent fonts across OSes.
- Default test runs exclude `[Category("Live")]` and `[Category("E2E")]` with
  `--treenode-filter "/*/*/*/*[(Category!=Live)&(Category!=E2E)]"`. E2E tests are also `[Explicit]`.
- TUnit exits with code 8 when a filter selects no tests. `tests/Directory.Build.props` ignores that code only for the
  E2E project and for runs that pass `-p:AllowNoTests=true` (the nightly Live run).

## Consequences

- The helper is ours to maintain if `HeadlessUnitTestSession`'s API changes in a later Avalonia release.
- The smoke tests run the real published app (Xvfb on Linux), not the headless platform, so production code doesn't
  depend on Avalonia.Headless.
