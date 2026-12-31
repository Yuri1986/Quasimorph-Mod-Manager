# 121 — Release pipeline (F21): report

2026-11-29 · PR #8 · plan: `plans/121-release-pipeline.md`

## Result

The release workflow builds, packages and smoke-tests all four RIDs and checks the asset names and checksums.
The dry run on PR #8 (Release run 2, version `0.0.0-dryrun.2`) passed on every job. No tag was pushed and no
release was created; the acceptance step (a real test tag) waits for the maintainer's go-ahead.

## What the dry run found

- **The old packaging shipped an executable that couldn't start on Windows and Linux.** A single-file publish
  leaves Avalonia's native libraries (`libSkiaSharp`, `libHarfBuzzSharp`) next to the executable, and the archive
  held only `QMM`. The new smoke test runs against the unpacked asset, so it failed with `DllNotFoundException`.
  Fix: `-p:IncludeNativeLibrariesForSelfExtract=true` for Windows and Linux (one file; the host extracts the
  libraries on first start). macOS keeps them next to `QMM` inside the signed bundle.
- osx-arm64: the bundle signed, `codesign --verify --deep --strict` passed after the `ditto` round trip, and the
  smoke tests passed against `QMM.app/Contents/MacOS/QMM`.

## Not verified

- Opening the bundle from Finder after a browser download (quarantine, "Open Anyway"): needs a real Mac.
- The window icon on Linux desktops and the Dock icon on macOS: not visible in CI.
- `gh release create` itself only runs for a real tag.

## Follow-ups

- A real icon to replace the placeholder `QMM.ico` / `QMM.icns`.
- The first real tag (for example `v0.1.0-alpha.1`, a pre-release) completes acceptance test 19's asset part.
