# 0007 — Velopack as the main install and self-update method

- Date: 2026-11-29
- Status: accepted by the maintainer (F21 thread); details settled by the F28 spike (`claude-working-directory/reports/128-velopack.md`); macOS parts superseded by ADR 0009 (macOS dropped); pre-releases superseded by ADR 0013 (update channels, `ChannelGithubSource`, fewer feed files); the Windows `Setup.exe` superseded by ADR 0014 (QMM's Inno Setup installer over Velopack's portable layout)

## Context

The spec's original self-update (F22) downloaded a plain archive, checked it against `SHA256SUMS.txt` and swapped the
running executable (`.old` rename) on Windows and Linux, and only revealed the new bundle on macOS. The maintainer asked for an
installer on Windows; a machine-wide MSI conflicts with an in-place swap (Program Files isn't writable, and Windows
Installer owns the files it installed).

Velopack (MIT, actively released, 1.2.161 in Sep 2026) builds a per-user Windows `Setup.exe` (no admin, Start-menu and
uninstall entries) plus a self-updating portable zip, a Linux AppImage (with a `.desktop` entry), and a macOS `.app`
/ `.pkg`, and updates from GitHub Releases with delta packages.

## Decision

- Velopack is the first-choice, supported install and update method.
- Other packages (the plain archives F21 builds) stay available. QMM tells their users about a new version and opens
  the release page; they update by hand.
- F22 shrinks to: detect the install kind, use Velopack's update manager behind a QMM interface, and notify-only for
  manual copies. F22's own download, checksum check and file swap are dropped.
- A spike (F28) comes before F22 and settles the open points below.

## Open points for F28

- macOS: Velopack's docs say signing and notarization are required and don't cover ad-hoc signing. No community
  report either way was found. If install and update don't work with an ad-hoc signature, macOS stays manual
  (notify only), which matches its "best effort" status.
- Linux: AppImage only, which needs FUSE on some systems (osu!, also shipped with Velopack, hit "fusermount:
  Permission denied" on Gentoo). The plain tar.gz stays as the fallback.
- Pre-releases: channels or the GitHub source's pre-release switch.
- Asset names, channels per RID, and whether `--updated-from` is still needed.

## F28 results

- macOS: `vpk pack --signAppIdentity -` signs the bundle ad-hoc; install and update work on Apple Silicon and Intel,
  and the signature stays valid after an update. Without that option the bundle signature doesn't verify. macOS ships
  the portable zip only (`--noInst`; the `.pkg` would be unsigned).
- Linux: the AppImage runs without `libfuse2` (it extracts itself). Corrected 2026-12-05 (plan 130): it never needs `libfuse2`, but without FUSE (`fusermount`) it only runs with `APPIMAGE_EXTRACT_AND_RUN=1`; see the spec, Release pipeline.
- Pre-releases: the GitHub source's pre-release switch; one channel per RID.
- Pack ID `QuasimorphModManager`, channel = RID; `--updated-from` dropped (`OnRestarted` covers it).

## Consequences

- One more dependency on a project maintained mostly by one person; the plain archives are the fallback if it stalls.
- The spec's asset list grows by Velopack's files, and acceptance test 19 tests the Velopack path.
