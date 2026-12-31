# 111b — SteamCMD hardening (RimSort comparison)

2026-11-30. Follow-up to F11. The maintainer asked to add RimSort's SteamCMD functionality to QMM.

## What RimSort does, and where QMM stood

RimSort (`app/utils/steam/steamcmd/wrapper.py`, GPL-3.0, read for design only, no code copied):

| RimSort | QMM before | This change |
| --- | --- | --- |
| Downloads SteamCMD from Valve's CDN at runtime into a configurable prefix | Same (F11) | — |
| Detects an install by file existence | Same (settings validation) | — |
| `check_steamcmd_runnable`: starts SteamCMD to catch missing 32-bit libs | Only during the bootstrap | **"Check SteamCMD"**: runs `+quit` on the existing install at any time, with the distro hint or a reinstall hint |
| Offers a reinstall | "Download SteamCMD" already re-bootstraps over the folder, but a bad download could overwrite a working copy | **Archive verified before extracting**, so a reinstall can't make things worse; spec now documents reinstall as the repair |
| No checksum | Archive damage noticed only if the zip/tar reader threw mid-extraction | **Content-Length check**, **full read-through**, **zip CRC-32 check** (the .NET reader doesn't check it; a test proved it), executable must be at the top level |
| Symlinks `<prefix>/steamapps/workshop/content/<app>` into the mods folder | Copies through staging with the safe swap (Install path) | Not adopted, see below |

## Not adopted

- **Symlinking the workshop folder into the mods folder.** It conflicts with the install path: QMM names folders `"<id> <Title>"`, keeps the user's own files across updates with the safe swap, backs up `modprefs.json`, and deletes SteamCMD's copy after install. A symlink would make SteamCMD's next download overwrite the installed mod in place (no rollback, user files lost), and would break when the SteamCMD folder moves.
- **Hash pinning.** Valve publishes no checksum and replaces the archive with each SteamCMD release; a pinned hash breaks on the next release. HTTPS from Valve's host vouches for origin.
- **Using a system-wide SteamCMD.** QMM deletes downloaded items after installing them, which would delete another tool's downloads. A user can still point the folder at any copy and check it.

## Design

- `ISteamCmdSelfUpdater` (`+quit`, second run after a non-zero exit) is now shared by the bootstrapper and the new `ISteamCmdHealthChecker`.
- `ISteamCmdArchiveVerifier` runs between download and extraction (new stage `Verifying`, "Checking the download...").
- `SteamCmdDownloadViewModel` gained `CheckCommand` (AutomationId `SteamCmdDownload.Check`); Cancel stops either.
- New package: `System.IO.Hashing` (MIT, Microsoft) for CRC-32.

## Tests

Unit: `SteamCmd/WhenCheckingSteamCmd/*`, `SteamCmd/WhenVerifyingSteamCmdArchive/ForDownloadedArchives`, two new bootstrap failures (short download, damaged download leaves the installed SteamCMD alone), `Settings/WhenCheckingSteamCmd/FromSettingsWindow`. Unit 1240/1240, Integration and UI green in the cloud container (Linux).

## Open

- Not tried against the real Valve archives here (the CDN is blocked in the cloud container); the nightly Live job bootstraps the real archive through the verifier on Windows and Linux.
