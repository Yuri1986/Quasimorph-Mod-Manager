# Quasimorph Mod Manager (QMM)

> **Work in progress.** QMM is in early development and not usable yet: there is no release, and the app only opens
> an empty window. Expect breaking changes.

QMM is a cross-platform (Windows, Linux) desktop app that installs and updates
[Quasimorph](https://store.steampowered.com/app/2059170/Quasimorph/) mods from the Steam Workshop (through SteamCMD),
from GitHub releases and from local archives, for non-Steam (GOG) copies of the game.

QMM doesn't include SteamCMD. When you click "Download SteamCMD" in the first-run wizard or the settings, QMM
downloads it from Valve's own server into a folder on your machine (by default inside QMM's data folder). SteamCMD is
Valve's software under Valve's terms; QMM never redistributes it.

The planned behaviour is specified in [docs/spec.md](docs/spec.md); the engineering rules are in
[CLAUDE.md](CLAUDE.md).

## Install

- **Windows:** download `QuasimorphModManager-win-x64-Setup.exe` from the
  [releases](https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases). The installer isn't code-signed, so
  SmartScreen may warn once (see below). It installs for your user only (no administrator rights), lets you
  pick the folder (default `%LOCALAPPDATA%\Programs\Quasimorph Mod Manager`) and the Start menu and desktop
  shortcuts. Uninstall it from Installed apps; it asks whether to delete QMM's data
  (`%LOCALAPPDATA%\QuasimorphModManager`) too. The portable zip runs from any folder without installing.
- **Linux:** download `QuasimorphModManager-linux-x64.AppImage`, keep it where you like (for example `~/Applications`),
  make it executable and start it. QMM's data is in `~/.local/share/quasimorph-mod-manager`. The tar.gz is the same
  app without self-update.

Both update themselves when a new release is out (More → Check for QMM updates).

## Windows: "Windows protected your PC"

QMM's Windows installer and app aren't code-signed, because a signing certificate costs money every year. The first
time you run the installer, Microsoft Defender SmartScreen may show "Windows protected your PC". Click **More info**,
check that the app is QMM, then click **Run anyway**. Some antivirus programs flag unsigned new apps the same way.
Download QMM only from this repository's [Releases](https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases) page.

## Linux requirements

QMM's Linux build is self-contained (.NET is inside), but it needs a few system libraries that minimal installs and
containers leave out. The nightly package tests start QMM in bare containers of these distros with only the packages
below (`.github/workflows/packages.yml`, job `distros`):

| Distro | Packages |
| --- | --- |
| Ubuntu 24.04 | `sudo apt install libicu74 libfontconfig1` |
| Debian 12 | `sudo apt install libicu72 libfontconfig1` |
| Fedora | `sudo dnf install libicu fontconfig` |
| Arch | `sudo pacman -S icu fontconfig ttf-dejavu` |

- **ICU** (`libicu`) is the one most often missing: without it QMM exits at once, before any window opens.
- **At least one font** that fontconfig knows: without any, QMM stops at startup ("Default font family name can't be
  null or empty"). Debian, Ubuntu and Fedora pull one in with fontconfig; on Arch, install one (for example
  `ttf-dejavu`).
- **AppImage:** it mounts itself with FUSE through `fusermount3` (package `fuse3`, preinstalled on most desktops; the
  old `libfuse2` isn't needed). Without FUSE, start it with `APPIMAGE_EXTRACT_AND_RUN=1 ./QuasimorphModManager-linux-x64.AppImage`.
- **Workshop browser:** WebKitGTK (`libwebkit2gtk-4.1-0` on Debian/Ubuntu, `webkit2gtk4.1` on Fedora,
  `webkit2gtk-4.1` on Arch). Without it QMM works, and the browser window says what to install.
- **SteamCMD** needs 32-bit libraries: `lib32gcc-s1` on Debian/Ubuntu, `glibc.i686 libstdc++.i686` on Fedora,
  `lib32-gcc-libs` on Arch (multilib).
- A desktop session (X11, or Wayland with XWayland) provides the rest.

## Stack

C# / .NET 10, Avalonia 12, CommunityToolkit.Mvvm, Microsoft.Extensions.DependencyInjection. Tests use TUnit,
Avalonia.Headless and Playwright.

## Build and test

Requires the .NET SDK pinned in [global.json](global.json) (10.0.404, later patches allowed).

```sh
dotnet build QMM.slnx
dotnet test --solution QMM.slnx --treenode-filter "/*/*/*/*[(Category!=Live)&(Category!=E2E)]"
```

- WebScript tests need Playwright's Chromium and WebKit once:
  `pwsh tests/QMM.Tests.WebScript/bin/Debug/net10.0/playwright.ps1 install chromium webkit`
  (`QMM_SKIP_WEBKIT=1` skips the WebKit runs where WebKit can't be installed).
- On Linux without a desktop, prefix the test command with `xvfb-run -a`.
- Linux tests in Docker (also on Windows with Docker Desktop): `scripts/test-linux.sh` or `scripts/test-linux.ps1`.

### End-to-end scenarios

`tests/QMM.Tests.E2E` drives a published QMM in a real window through the same scenarios on both systems (plan 132):
Appium 3 with the NovaWindows driver on Windows, a small AT-SPI client on Linux. Each scenario makes a fake game
install in a temp folder and never touches a real one. They are `[Explicit]` and carry `[Category("E2E")]`;
scenarios that download from the real Workshop also carry `Steam`, and the installer tests carry `Package`.

```sh
dotnet publish src/QMM.App -c Release -r <win-x64|linux-x64> -o <publish folder>
export QMM_E2E_APP=<publish folder>/QMM          # QMM.exe on Windows
```

- **Windows:** `npm install --global appium@3`, `appium driver install --source=npm appium-novawindows-driver`, start
  `appium --port 4723`, then
  `dotnet run --project tests/QMM.Tests.E2E -- --treenode-filter "/*/*/*/*[(Category=E2E)&(Category!=Package)&(Category!=PostRelease)&(Category!=Linux)]"`.
  Run `chcp 65001` first on a console with another code page, or NovaWindows' session start can time out.
  `QMM_E2E_MACHINE_SETUP=1` also runs the detection scenario, which writes GOG's registry key (only on a machine
  without Quasimorph).
- **Linux:** packages `xvfb at-spi2-core dbus libwebkit2gtk-4.1-0 xdg-desktop-portal-gtk lib32gcc-s1` (plus `wine64`
  and `gcc-mingw-w64-x86-64` for the Wine scenarios, see the Linux job in `.github/workflows/e2e.yml` for
  their variables), then inside `xvfb-run -a dbus-run-session --`: start `/usr/libexec/at-spi-bus-launcher
  --launch-immediately &` and run the same command with `(Category!=Windows)`.
- CI runs them in the full suite (`e2e.yml`): nightly, on demand (Actions → Full suite), before every release and on
  every pull request that changes more than docs (ADR 0015); the `Package` ones run from the installed
  Setup.exe and AppImage (`packages.yml`). The CI groups are described in ADR 0011.

## Code style

`.editorconfig` is the stock `dotnet new editorconfig` with one approved change (no primary constructors, see `CLAUDE.md`), enforced down to `suggestion` level:

```sh
scripts/cleanup.sh        # or scripts/cleanup.ps1
dotnet format QMM.slnx --verify-no-changes --severity info
```

## Command-line switches

| Switch | Effect |
| --- | --- |
| `--version` | Prints the version and exits. |
| `--app-data <path>` | Uses `<path>` instead of the platform app-data folder (nothing is stored there yet). |
| `--exit-after-startup` | Exits as soon as the main window has opened (smoke tests). |
| `--update-feed <folder or URL>` | Test only: a Velopack copy updates from this feed instead of GitHub, for this run. |
| `--github-api <URL>` | Test only: GitHub requests go to this base address (the E2E fake GitHub), for this run. |
| `--webview-debug-port <port>` | Test only: the Windows Workshop browser serves the DevTools Protocol on this port. |

## Licence

[MIT](LICENSE)
