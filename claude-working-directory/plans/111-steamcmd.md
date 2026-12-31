# F11 — SteamCMD (plan)

Brief: `plans/001-features.md` → F11. Spec: "SteamCMD", Platform specifics (SteamCMD row, Linux 32-bit hint), First-run wizard step 3, Log pane.

## Design

**QMM.Core/SteamCmd** (interfaces in `Abstractions/`, records in `Models/`, implementations in `Services/`):

| Type | Job |
| --- | --- |
| `ISteamCmdPlatform` (extended, F02's interface) | per-OS executable name, archive URL, missing-library hint. The brief calls it `ISteamCmdFlavour`; the existing F02 interface already is that, so it is extended instead of adding a second one. |
| `IExecutableFileMarker` | per-OS "chmod +x" (Linux/macOS: `File.SetUnixFileMode`; Windows: nothing to set). Core can't make OS calls, so this is a Platform implementation. |
| `ISteamCmdArchiveDownloader` | GET the archive with progress (Content-Length), timeout, partial file deleted on failure. |
| `ISteamCmdArchiveExtractor` | `.zip` / `.tar.gz` through `IFileSystem`, zip-slip check, symlinks only inside, reports executable entries. Private to SteamCmd; F16 adds a general `IArchiveExtractor` (agreed with the F16 thread: whoever merges second may switch, but that one doesn't keep Unix modes). |
| `ISteamCmdProcess` | runs SteamCMD from its folder, logs each line as Information (log pane), detects missing libraries, turns a failed start into a problem. |
| `ISteamCmdMissingLibraryDetector` | "error while loading shared libraries" or "linux32/steamcmd: No such file or directory". |
| `ISteamCmdOutputParser` | the two English result lines, unanchored. |
| `ISteamCmdBootstrapper` | download → extract → mark executable → `+quit` (exit 0 required). |
| `ISteamCmdClient` | one batched anonymous call; missing result line = failure; reported path used. Folder from settings. |

All transient (no state, no disposables); `SteamCmdOptions` singleton instance. Registered by `AddQmmSteamCmd()` (Core) and `AddQmmSteamCmdPlatform()` (Platform, extended).

**QMM.App/SteamCmd:** `SteamCmdDownloadViewModel` + `SteamCmdDownloadView` (Download, Cancel, progress bar, status), used by the wizard and the Settings window through `SettingsFormViewModel.AttachSteamCmdDownload`. Success revalidates the SteamCMD box, so the default folder turns ✓ without being saved, and the wizard stops opening at startup (the F08 behaviour the maintainer kept until F11).

## Tests

- Unit: parser (recorded lines, localized noise), client (batch arguments, mixed results, missing line, missing libraries, failed start, unset folder), bootstrapper (happy path, stages, missing libs, non-zero exit, HTTP error, bad archive, relative folder, cancellation), extractor (zip-slip, symlink escape, unknown format, zip exec bits), wizard and Settings view models.
- UI (headless): the wizard's Download button turns the SteamCMD status ✓.
- Integration (Linux/macOS): real temp folder, the archive holds a shell script standing in for SteamCMD, so extraction, chmod and the process run are real.
- Live: bootstrap into temp and download `3348894966` (nightly, Windows + Linux).
