# 0019 — Guardrail checks for the engineering rules

- Date: 2026-12-08
- Status: requested by the maintainer on 2026-12-08; accepted when the maintainer merges it

## Context

CLAUDE.md states the architecture rules in prose: Core and Platform know nothing about the UI, Windows and Linux code
stay apart, services wrap the file system, time, processes, HTTP and the environment, classes stay small. Two code
reviews (the second on 2026-12-07) still found code that broke these rules. Prose rules are only checked when someone
reads the code with them in mind; nothing failed when they were broken.

## Decision

Four machine checks, run by every build or every unit test run:

- **Dependency direction** (`tests/QMM.Tests.Unit/Architecture/WhenInspectingSrcAssemblies/ShouldKeepDependencyDirection`):
  by reflection over the three src assemblies (base types, interfaces, fields, properties, events, constructor and
  method signatures, generic arguments included):
  - QMM.Core references no Avalonia assembly, QMM.Platform or QMM.App; QMM.Platform references no Avalonia and not
    QMM.App.
  - In QMM.Platform, `Windows` types don't name `Linux` types, and the reverse.
  - Types in a `Services` namespace don't name `Views` types, and name `ViewModels` types only of their own concern
    (openers, factories and the dialog service legitimately create the view models of their concern; 17 types did
    when this was measured, too many for an allow-list).
  - Types in a `Models` namespace don't name `Services`, `ViewModels` or `Views` types.
- **Constructor size** (`ShouldKeepConstructorsSmall`): no non-private constructor of a src class or struct (positional
  records included) has more than 10 parameters. The classes above the limit today are a ratchet: each keeps its current count as its own
  ceiling, and the test fails when one grows or when an entry could come down.
- **Banned APIs**: `Microsoft.CodeAnalysis.BannedApiAnalyzers` (MIT, build-time only) in the three src projects, with
  one shared `src/BannedSymbols.txt`. It bans `System.IO.File`, `Directory`, `FileInfo`, `DirectoryInfo`,
  `DateTime.Now/UtcNow/Today`, `DateTimeOffset.Now/UtcNow`, `Process.Start`, the `HttpClient` constructors,
  `Environment.GetEnvironmentVariable(s)` and `Thread.Sleep`, each with a message that names the abstraction to use.
  RS0030 fails the build because warnings are errors. The real wrappers (`SystemClock`, `SystemEnvironment`,
  `SystemProcessLauncherBase`) and the one call into a third-party API that needs a `DirectoryInfo`
  (`VelopackUpdateSourceFactory`) suppress it locally with `#pragma warning disable RS0030` and a comment.
- **Equality contract** (`ShouldHonourEqualityContract`): every non-record src type that writes its own
  `Equals(object)` has a sample pair of equal instances built from different input; the test asserts `Equals` both
  ways and equal hash codes, and fails for a type without a pair.

## Why

- A failing build or test is noticed at once, by people and by Claude Code; a review comment comes late and only when
  someone looks.
- Reflection over compiled assemblies needs no extra package and sees exactly what ships.
- An allow-list inside the test makes every exception visible in one place, with its reason, and the stale-entry
  checks keep the lists from outliving their need.

## Consequences

- The checks are tripwires, not refactoring targets. A new allow-list entry, a higher ceiling, a new
  `#pragma warning disable RS0030` or a removed ban needs the maintainer's approval, like any SOLID exception.
- Entries leave the lists as the code improves; the tests fail until a stale entry is removed or a ceiling lowered.
- The checks look at signatures, not method bodies: a service that creates another concern's view model inside a
  method without naming it in a field or parameter is not caught. The banned-API analyzer covers bodies.
