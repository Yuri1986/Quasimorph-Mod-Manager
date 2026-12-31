# 134 — Install and uninstall choices (issues #71–#74)

Decided by the maintainer on 2026-12-06 in the project thread "Design Windows install and uninstall choices" (proposal:
"QMM install and uninstall choices (#71–#74)"). ADR 0014.

## Findings

Velopack 1.2.161's `Setup.exe` has no pages (folder only through `--installto`), shortcuts are fixed by
`vpk pack --shortcuts`, its uninstall hook may show no UI (30 s, can't cancel), and its MSI offers only per-user or
Program Files. A `.portable` marker keeps Velopack updating a folder while it skips the uninstall entry and shortcuts.

## Decisions (maintainer)

1. Inno Setup wizard over Velopack's portable layout (not: keep Setup.exe with choices in QMM; not WiX/NSIS).
2. Data separate from the app: `%LOCALAPPDATA%\QuasimorphModManager`, app in `%LOCALAPPDATA%\Programs\Quasimorph Mod Manager`.
3. Start menu shortcut on, desktop off by default.
4. No migration: the maintainer removes the dev.1/dev.2 installs and data by hand.
5. Linux data folder `~/.local/share/quasimorph-mod-manager`.

## PR 1 (this change): Windows installer and data folder

- `scripts/installer/windows/QMM.iss`; `packages.yml` compiles it over the portable zip and replaces Velopack's
  `Setup.exe` under the same asset name; `full-suite.yml` runs on changes to `scripts/installer/**`.
- QMM: `WindowsAppDataLocation` / `LinuxAppDataLocation` renamed folders; `InstallerEntryVersionSync` (Core) over
  `ICurrentUserRegistry` (Windows) rewrites the entry's `DisplayVersion` as the first startup step; Linux no-op.
- Tests: unit (sync cases, startup order, folder names), integration (real HKCU, Windows), package tests in
  `packages.yml` and `post-release.yml` through `scripts/package-tests/windows-installer.ps1`.
- Docs: spec (Platform specifics, QMM self-update, new "Installing and uninstalling", Release pipeline), ADR 0014,
  ADR 0007 status, `docs/releasing.md`, README "Install".
- Rebased after the icon (#75, PR #79) and dialog-sizing (#77/#78) PRs.

## PR 2: Linux desktop integration and Remove QMM

- First-run wizard step "Desktop integration" and the same switches in Settings: application-menu entry
  (`~/.local/share/applications/quasimorph-mod-manager.desktop` + icon under `~/.local/share/icons/hicolor/`) and a
  desktop shortcut (XDG desktop folder, executable and trusted for GNOME). `Exec=` refreshed at startup from
  `$APPIMAGE` when the file moved.
- More → "Remove QMM from this computer…": Linux removes the entries, asks about the data (default keep), offers to
  delete the AppImage or tar.gz folder, exits; Windows starts the installer's uninstaller.
- AT-SPI confirmation flow for both.

Status (2026-12-06): desktop integration merged (PR #84); Remove QMM in the next PR.
- Core: `IDesktopIntegration` (IsAvailable, GetState, ApplyAsync, RefreshAsync), `IDesktopEntryFormatter`,
  `DesktopIntegrationState`, `ApplicationExecutable`, `IApplicationIcon` (App embeds `Assets/QMM.png`).
- Platform: `LinuxDesktopIntegration` (XDG paths, `X-QMM-Managed=true` marker, gio trust best-effort),
  `WindowsDesktopIntegration` (unavailable, no-ops). StartupSequence step "desktop-entries" refreshes `Exec=`.
- App: `DesktopIntegrationViewModel` + view, on the wizard's Ready step (proposes menu entry only) and in Settings →
  Desktop (Linux only); counted in Save (n).
- Tests: formatter and view-model unit tests, Settings/wizard tests via `FakeDesktopIntegration`, integration tests
  on a temp home (Linux only), a headless UI test of the Desktop section.

Remove QMM (second PR):
- Core: `IQmmRemoval` (GetOptions, RemoveAsync), `QmmRemovalKind` (NotInstalled, Uninstaller, InApp),
  `QmmRemovalOptions`, `QmmRemovalRequest`; `IInstalledCopy` / `InstalledCopy` (uninstall entry for the running copy,
  now also used by `InstallerEntryVersionSync`).
- Platform: `WindowsQmmRemoval` (starts `UninstallString` without waiting; portable: names the folder with
  Update.exe), `LinuxQmmRemoval` (entries, then data and AppImage when asked; never a custom `--app-data`).
- App: `QmmRemovalWorkflow` (confirm / dialog / message, then shutdown), `RemoveQmmDialogViewModel` + view, More menu
  item `More.RemoveQmm`.
- Not automated: launching the real Inno uninstaller from QMM (the package tests already cover the uninstaller itself).
