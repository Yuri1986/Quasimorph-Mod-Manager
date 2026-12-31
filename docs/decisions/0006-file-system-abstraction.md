# 0006 — File system abstraction: TestableIO System.IO.Abstractions

- Date: 2026-11-29
- Status: proposed in F01 (PR for `plans/101-core-infrastructure.md`); accepted when the maintainer merges it

(0005 is reserved for the Windows E2E driver decision from F23.)

## Context

CLAUDE.md requires the file system behind an interface (`IFileSystem`) with an in-memory fake for unit tests. The F01
brief left open whether to write a thin own interface or wrap `System.IO.Abstractions` (TestableIO, MIT).

## Decision

- Use TestableIO's `IFileSystem`. QMM.Core references only the interfaces package
  (`TestableIO.System.IO.Abstractions`), so Core still can't touch the disk. QMM.Platform references the wrappers
  package and registers the real `FileSystem`. Tests use `MockFileSystem` from the testing-helpers package, through
  `FakeFileSystem` in `QMM.Tests.Common`, which adds fault injection (a failing `File.Move`).
- No own `IFileSystem` interface.

## Why

- Later features (install pipeline, safe swap, trash fallback, archive import, logging retention) need most of
  `File`, `Directory`, `Path`, `FileInfo` and `DirectoryInfo`. An own interface would grow to the same surface, and its
  fake would be ours to keep correct (path normalization, case sensitivity per OS, attributes, timestamps).
- `MockFileSystem` is mature, widely used and MIT-licensed, and mirrors `System.IO` closely, so code reads like plain
  .NET.

## Consequences

- One more dependency family (three packages from the same project, same version, pinned in
  `Directory.Packages.props`).
- `IFileSystem` is a facade over several smaller interfaces (`IFile`, `IDirectory`, `IPath`, ...). Services should
  still only use the parts they need; interface segregation applies to QMM's own interfaces.
- Behaviour that `MockFileSystem` can't reproduce faithfully (real atomic rename, permissions, locking) is covered by
  integration tests on a real temp folder.
