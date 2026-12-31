# 0014 — Windows installer with Inno Setup over Velopack's portable layout

- Date: 2026-12-06
- Status: decided by the maintainer on 2026-12-06 (project thread "Design Windows install and uninstall choices", issues
  #71–#74); accepted when the maintainer merges it
- Amends: ADR 0007 (the Windows `Setup.exe` is no longer Velopack's; Velopack still builds the packages and applies
  updates)
- Amended 2026-12-12 by the maintainer: the More menu's "Remove QMM from this computer" was removed; the uninstaller, Installed
  apps and, on Linux, Settings → Desktop plus deleting the files are the ways to remove QMM (see `docs/spec.md`,
  "Installing and uninstalling")

## Context

Testing v1.0.0-dev.2, the maintainer found that Velopack's `Setup.exe` asks nothing: it installs into
`%LOCALAPPDATA%\QuasimorphModManager` (#71), always creates a Desktop and a Start menu shortcut (#74), and its
uninstall never asks whether to delete QMM's settings and logs (#72). They also wants the data folder named after the
product, not `QMM` (#73).

Velopack 1.2.161 can't do any of this (checked in its docs and source on 2026-12-06):

- `Setup.exe` is a one-click installer with no pages; the folder can only be changed with `--installto` on the command
  line.
- Shortcuts are fixed when the package is built (`vpk pack --shortcuts`).
- The uninstall hook gets 30 seconds, must show no UI and can't cancel.
- Its MSI (`--msi`) only offers per-user or per-machine (`Program Files`, needs admin), with no folder browser and
  no shortcut or data choice.
- It deletes its whole install folder on uninstall, which is why `<AppData>` had to be another folder.

Two facts from Velopack's source make an installer of our own possible: a folder with a `.portable` marker file is
still updated by Velopack, but Velopack then skips the uninstall registry entry and the shortcuts; for a non-portable
install it rewrites the entry (including `UninstallString`) on every update.

## Decision

The Windows `Setup.exe` asset is built with Inno Setup (`scripts/installer/windows/QMM.iss`, compiled in
`packages.yml` with the Inno Setup 6 that the `windows-latest` image includes). It installs the contents of Velopack's
portable zip, per user and without admin rights:

1. A folder page, default `%LOCALAPPDATA%\Programs\Quasimorph Mod Manager` (Inno's `{autopf}` for a per-user install).
   Browsing to a parent folder appends `Quasimorph Mod Manager`.
2. "Create a Start menu shortcut" (checked) and "Create a desktop shortcut" (unchecked).
3. "Start Quasimorph Mod Manager" at the end.

Its uninstaller removes the shortcuts, the uninstall entry and QMM's own items in the install folder by name (never
the whole folder), refuses to run while QMM runs from that folder, and then asks whether to delete QMM's data
(`%LOCALAPPDATA%\QuasimorphModManager`), default No. A silent uninstall keeps the data unless `/DELETEDATA` is given.

Velopack keeps building the packages, the feed and the portable zip, and applies updates to the installed copy as it
does to the portable zip. Because Velopack skips the uninstall entry of a portable layout, QMM rewrites the entry's
`DisplayVersion` at startup when the installer installed the running copy (`WindowsInstallerEntryVersionSync`).

`<AppData>` becomes `%LOCALAPPDATA%\QuasimorphModManager` on Windows and `$XDG_DATA_HOME/quasimorph-mod-manager` on
Linux. No released version used the old `QMM` / `qmm` folders except developer builds, which the maintainer removes by hand, so
nothing is migrated. The rename ships in the same change as the installer, because Velopack's `Setup.exe` installed
into `%LOCALAPPDATA%\QuasimorphModManager` and would have deleted the data with the app.

## Alternatives

- **Keep Velopack's `Setup.exe` and move the choices into QMM** (shortcuts on first run, a Settings switch for deleting
  data on uninstall): no folder page, and the uninstall still can't ask.
- **Velopack's MSI:** per-user or Program Files only, no shortcut or data choice; per-machine installs need admin to
  update.
- **WiX or NSIS:** the same result with OSI-approved licences (MS-RL, zlib) and more script to write. Inno Setup's
  licence allows any use without a fee; its authors ask commercial users with more than USD 5,000 a year in revenue
  (donations included) to buy a licence, which QMM isn't.

## Consequences

- Still one unsigned download, so SmartScreen warns once, as before (code signing stays out of scope).
- The asset keeps its name, `QuasimorphModManager-win-x64-Setup.exe`, so links and the asset check don't change.
- The package tests install into a chosen folder and the default one, check the shortcuts, the entry's version before
  and after a self-update, that Velopack adds no shortcut or entry of its own, an uninstall that keeps the data and
  other files in the folder, and one that deletes the data.
- Copies installed by Velopack's old `Setup.exe` keep updating from the same feed but stay in the old layout; their
  data is in `%LOCALAPPDATA%\QMM` until the new version runs, after which it is in the Velopack install folder that
  their uninstall deletes. Developer builds only; uninstall them before installing a build with this installer.
- Linux has no installer; QMM itself offers the application-menu entry and desktop shortcut (first-run wizard,
  Settings → Desktop) and "Remove QMM from this computer" with the same data question (More menu; on Windows it starts
  this installer's uninstaller).
