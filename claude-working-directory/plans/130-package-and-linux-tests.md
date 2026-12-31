# 130 — Installation package and Linux confirmation tests

Approved by the maintainer on 2026-12-05 as proposed (proposal doc "QMM: installation package and Linux confirmation tests"),
including the test-only `--update-feed` switch. Everything runs free on GitHub's standard runners (public repository).
Ordinary pull requests run none of it, so the required checks stay as fast as today.

## Pull requests, in order

1. **Test-only update feed.** `--update-feed <folder or URL>` for Velopack copies: `StartupOptions.UpdateFeed`,
   `IVelopackUpdateSourceFactory` (GitHub source, or `SimpleFileSource` / `SimpleWebSource` for the feed), a warning
   in the log when it is used, never saved. Spec "Command line" and "QMM self-update".
2. **Package life-cycle tests** (`.github/workflows/package-tests.yml`, reusable, called by `release.yml` and
   `nightly.yml`).
   - Windows: `Setup.exe --silent`; install folder, shortcut and uninstall entry; start, version and install kind;
     self-update to a second build (`0.0.2-…`) from a local feed through the UI (Appium/NovaWindows click on
     "Update now"), setting kept, "Updated to" shown; uninstall from the registry's `UninstallString` with `--silent`,
     which must keep `%LocalAppData%\QMM`.
   - Linux: AppImage start with and without `libfuse2`; self-update through Velopack's updater for now (PR 4 replaces
     it with a UI click); tar.gz start.
   - A real tag runs install, start and uninstall only (the update needs a second build).
3. **Distro matrix** in Docker (`ubuntu:24.04`, `debian:12`, `fedora:latest`, `archlinux:latest`): tar.gz and AppImage
   start and pass the smoke test under Xvfb with only the packages a user installs. README "Linux requirements" lists
   them (libicu is the one bare images lack).
4. **Linux confirmation job** (nightly, plus PRs touching Linux platform code): Wine prefix from `wineboot`, fake
   Heroic configs (native, Flatpak, Proton-style), a mingw `Quasimorph.exe` under Wine for the guard, real Trash, real
   SteamCMD, driven over AT-SPI2 by a small C# client on Tmds.DBus. The spike passed on 2026-12-05: AutomationIds
   arrive as AT-SPI accessible IDs. ADR records the driver choice.
5. **Workshop browser in WebView2** (issues #22, #23): Playwright for .NET connects over CDP
   (planned with `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS`; on the runner neither it nor WebView2's policy reached QMM's WebView2, so QMM got the test-only `--webview-debug-port`) inside the nightly Windows E2E job.

Issue #24 is closed by the nightly Live test `ForAcceptanceTestRepository`.

## Not automated

In-game effects, what a real Heroic install writes, the real GitHub feed update (test 19), WebKitGTK page content,
Wayland/HiDPI, SmartScreen.
