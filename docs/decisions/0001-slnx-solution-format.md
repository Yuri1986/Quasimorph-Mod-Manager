# 0001 — QMM.slnx as the only solution file

- Date: 2026-11-29
- Status: accepted

## Context

.NET 10 creates solutions in the XML `.slnx` format by default, and Rider opens it. The older `.sln` format would only
be needed for tools that can't read `.slnx`.

## Decision

The repository has one solution, `QMM.slnx`, with solution folders `src` and `tests`. No `.sln` is added without
the maintainer's approval. Rider's team-shared settings live next to it in `QMM.slnx.DotSettings`.

## Consequences

- Verified with SDK 10.0.404: `dotnet build`, `dotnet test --solution` and `dotnet format` all accept `QMM.slnx`.
- Tools that only understand `.sln` can't be used without revisiting this decision.
