# 128 — Velopack packaging spike and release integration (F28)

2026-11-29 · requested by the maintainer · brief: `plans/001-features.md`, F28 · ADR 0007

## Goal

Prove Velopack on all four RIDs in CI (pack, install, update), answer ADR 0007's open points, then add the Velopack
packages to every release next to the plain archives.

## Spike (first, throwaway)

- `spike/VelopackSpike/`: a tiny console app outside `QMM.slnx` with `VelopackApp.Build().Run()` and an `UpdateManager`
  on a local folder feed (`SimpleFileSource`). `info` prints the install state; `update <feed>` downloads and applies.
- `spike/velopack-spike.sh` + `.github/workflows/velopack-spike.yml` (runs on pushes to this branch only): publish the
  app as 1.0.0 and 1.0.1 exactly like QMM (self-contained single file), `vpk pack` both with a channel per RID, install
  1.0.0 (Windows `Setup.exe --silent`, Linux AppImage in `$HOME`, macOS portable `.app` in `~/Applications`), update
  to 1.0.1 from the feed, and check the version, the hooks and (macOS) the signature before and after.
- Matrix: win-x64, linux-x64, osx-x64, and osx-arm64 three times (no signing arguments; `--signAppIdentity -`;
  a browser-style quarantine attribute on the installed app).
- Linux FUSE: run the AppImage on the runner (no `libfuse2` on ubuntu-24.04) and in an `ubuntu:24.04` container with
  no FUSE at all, plain and with `APPIMAGE_EXTRACT_AND_RUN`.
- A local feed instead of a GitHub Release feed: publishing a release needs a tag, and the `v*` ruleset makes tags
  permanent. The GitHub source only changes where the same files are downloaded from.
- The spike files are deleted before merge; the report links the runs and the commit that held them.

## Questions to answer in the report

1. Does `vpk` sign ad-hoc without a Developer ID, and do install and update work on Apple Silicon that way?
2. Does the AppImage run without `libfuse2`?
3. Pre-releases: channels or the GitHub source's pre-release switch?
4. Asset names and channels per RID; is `--updated-from` still needed?

Then ask the maintainer: macOS through Velopack, or macOS manual (notify only).

## Integration (after the maintainer's answer)

- `release.yml`: install `vpk` (pinned), `vpk pack` per RID after the publish step, upload its files with the plain
  archives; smoke-test the Velopack install where it's cheap.
- `VelopackApp.Build().Run()` at the start of `Main` (moved here from F22): without it a Velopack install can't run its
  hooks, so the packages wouldn't be installable.
- `SHA256SUMS.txt` and `scripts/verify-release-assets.sh` cover the new names; the script test is extended.
- Spec: Release pipeline and QMM self-update asset lists, `--updated-from`, pre-release mapping. ADR 0007 status.
