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

## Linux requirements

QMM's Linux build is self-contained (.NET is inside), but it needs a few system libraries that minimal installs and
containers leave out. The nightly package tests start QMM in bare containers of these distros with only the packages
below (`.github/workflows/package-tests.yml`, job `distros`):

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

## Code style

`.editorconfig` is the stock `dotnet new editorconfig`, enforced down to `suggestion` level:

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

## Licence

[MIT](LICENSE)
