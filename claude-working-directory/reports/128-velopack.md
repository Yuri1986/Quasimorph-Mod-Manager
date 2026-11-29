# 128 — Velopack spike and release integration (F28): report

2026-11-29 · plan: `plans/128-velopack.md` · ADR 0007

## Spike

Throwaway console app (`spike/`, commit `c2049ff`, deleted before merge) published exactly like QMM
(self-contained single file), packed with `vpk` 1.2.161 as 1.0.0 and 1.0.1, 1.0.0 installed, then updated from a
local folder feed with `UpdateManager`. Green run on every RID:
https://github.com/Yuri1986/Quasimorph-Mod-Manager/actions/runs/46294929837

| Job | Install | Update 1.0.0 → 1.0.1 | Notes |
| --- | --- | --- | --- |
| win-x64 | `Setup.exe --silent` → `%LocalAppData%\<packId>` | passed | no admin, no prompt |
| linux-x64 (ubuntu-24.04, no `libfuse2`) | AppImage copied to `$HOME/apps` | passed | updater replaces the `.AppImage` file in place |
| osx-arm64, no signing arguments | portable zip → `~/Applications` | passed | bundle signature **invalid** (see below) |
| osx-arm64, `--signAppIdentity -` | portable zip | passed | valid ad-hoc bundle signature before and after the update |
| osx-arm64, quarantine attribute on the install | portable zip | passed | the updated bundle has no quarantine attribute |
| osx-x64 (macos-15-intel), no signing arguments | portable zip | passed | |

## Answers

1. **macOS ad-hoc.** `vpk` doesn't sign anything by default: the binaries keep the ad-hoc/linker signatures the .NET
   SDK and Rust linker give them, but the bundle itself has no sealed resources, so
   `codesign --verify --deep --strict` fails ("code has no resources but signature indicates they must be present").
   A quarantined bundle in that state is the kind Gatekeeper reports as "damaged" rather than offering "Open Anyway".
   **`--signAppIdentity -` makes `vpk` sign ad-hoc** (with the hardened-runtime flag): "valid on disk, satisfies its
   Designated Requirement", and still valid after Velopack replaced the bundle. Install and update work on Apple
   Silicon and Intel. The `.pkg` is unsigned (`pkgutil`: no signature); `--signInstallIdentity` needs a real
   Developer ID Installer certificate.
   - Not testable in CI: the Finder first-launch flow. It should be the same as today's `QMM.app` zip (one
     "Open Anyway" in Privacy & Security). Updates are downloaded by Velopack, not a browser, so they carry no
     quarantine attribute and shouldn't prompt again. Verify on a real Mac during acceptance test 19.
2. **Linux FUSE.** The AppImage runs without `libfuse2`: Velopack's runtime prints
   "No suitable fusermount binary found" and falls back to extracting itself to `/tmp`. Install, update and restart
   all worked that way on the runner and in this project's cloud container (no FUSE at all). In a bare
   `ubuntu:24.04` container the app then stopped on missing `libicu`, a .NET requirement unrelated to FUSE (desktop
   systems have it). The tar.gz stays the fallback.
3. **Pre-releases.** Use Velopack's GitHub source switch, `new GithubSource(repoUrl, token: null, prerelease)`, driven
   by QMM's pre-release setting. Channels stay one per RID; beta channels would double the asset set for no gain,
   since GitHub already marks `-` tags as pre-releases (`release.yml`). Turning the setting off on a beta doesn't
   downgrade (Velopack refuses a downgrade unless `AllowVersionDowngrade`), so the user stays on the beta until a
   newer stable release.
4. **Channels, asset names, `--updated-from`.**
   - Channel = RID (`win-x64`, `linux-x64`, `osx-arm64`, `osx-x64`); the default channels (`win`, `linux`, `osx`)
     would collide for the two macOS builds. The installed copy remembers its channel, so the app needs no
     `ExplicitChannel`.
   - Files per RID: `<packId>-<channel>-Setup.exe` (Windows) / `-Setup.pkg` (macOS), `<packId>-<channel>-Portable.zip`
     (Windows, macOS), `<packId>-<channel>.AppImage` (Linux), `<packId>-<version>-<channel>-full.nupkg`,
     `<packId>-<version>-<channel>-delta.nupkg` (only when the previous release's full package is in the output
     folder), `releases.<channel>.json`, `assets.<channel>.json`, `RELEASES-<channel>`.
   - `--updated-from` isn't needed: `VelopackApp.OnRestarted` runs once after an update restart with the new version
     (seen in every job), which is what "Updated to <version>" needs.

## Findings that shape the integration

- **Pack ID must not be `QMM` on Windows.** Velopack installs to `%LocalAppData%\<packId>` and deletes that folder on
  uninstall, and QMM's `<AppData>` is `%LocalAppData%\QMM` (settings, state, logs). The pack ID becomes
  `QuasimorphModManager` (title "QMM"), so the install lives in `%LocalAppData%\QuasimorphModManager`.
- `vpk` on Linux needs `squashfs-tools` and `zstd` (missing in the cloud container; installed in the workflow).
- `VelopackApp.Build().Run()` must be the first thing in `Main`: install, update and uninstall run the app with hook
  arguments and expect it to exit at once.
- `OnAfterUpdateFastCallback` is Windows-only (CA1416); F22 should use `OnRestarted`.
- Deltas need the previous release's full package next to the new one (`vpk download github` before `vpk pack`);
  without it every update is a full download (~37 MB for the spike, more for QMM). Velopack falls back to the full
  package anyway, so deltas are an optimisation.
- `vpk` refuses versions below 0.0.1, so the release dry-run version moved from `0.0.0-dryrun.<n>` to
  `0.0.1-dryrun.<n>` (still below any real release).
