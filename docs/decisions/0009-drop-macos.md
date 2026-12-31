# 0009 — Drop macOS as a target platform

- Date: 2026-11-29
- Status: accepted by the maintainer (project chat, 2026-11-29)
- Supersedes: the macOS parts of ADR 0002, ADR 0005 and ADR 0007, and the spec's earlier "macOS is best effort"
  target with a `QMM.app` bundle

## Context

QMM installs mods into non-Steam (GOG) copies of Quasimorph. The game has no native macOS build. What runs on a Mac
is a wrapper that bundles Steam, so a Mac user has a Steam copy, which QMM doesn't target; a GOG copy on a Mac would run
the Windows build under CrossOver or Wine, and nobody has asked for that case.

Keeping macOS cost real work for no user: a `QMM.app` bundle with ad-hoc signing, two macOS release runners
(`osx-arm64`, `osx-x64` on an Intel runner), a macOS PR CI job (the slowest of the three), Velopack's macOS packages,
per-OS code in QMM.Platform (app data, game and game-data detection, Finder trash, `ps`-based process detection,
`open`, the SteamCMD macOS archive) with its tests, and a Mac2 E2E driver that was never tried.

## Decision

- QMM targets **Windows (`win-x64`) and Linux (`linux-x64`)** only. On Linux the game runs natively if a native build
  exists, or under Wine, Proton or Heroic.
- On any other OS the composition root throws `PlatformNotSupportedException` ("QMM runs on Windows and Linux.").
- Removed: `src/QMM.Platform/MacOS/` and its tests, `src/QMM.App/Packaging/MacOS/` (Info.plist template, `.icns`),
  `scripts/package-macos.sh`, the `osx-*` RIDs and their assets in `release.yml` and `scripts/verify-release-assets.sh`,
  the `macos-latest` job in `ci.yml`, macOS goldens support, and the Mac2 driver from the E2E tool set.
- A `Quasimorph.app` bundle no longer counts as a valid game folder, and an empty Launch command no longer means
  `open Quasimorph.app`.
- `UnixExecutableFileMarker` (shared by Linux and macOS) moved to `Linux/` as `LinuxExecutableFileMarker`.

## Consequences

- Required PR checks are `windows-latest` and the Linux job; the `macos-latest` check no longer runs, so the `main`
  ruleset must stop requiring it.
- A release has two platform builds: the Velopack Windows installer and portable zip, the Linux AppImage, their feed
  files, and the plain `win-x64` zip and `linux-x64` tarball.
- `QMM.Platform` keeps its OS-first layout (`Windows/`, `Linux/`, `Shared/`), so adding an OS later is additive. Bringing
  macOS back would mean restoring the removed code from git history (the commit that adds this ADR) and re-running the
  F28 Velopack checks on macOS.
- Developers can still work on a Mac (the solution builds there), but nothing tests or ships QMM on macOS.
