# Quasimorph Mod Manager (QMM)

[![Latest release](https://img.shields.io/github/v/release/Yuri1986/Quasimorph-Mod-Manager?include_prereleases&sort=semver&label=release)](https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases)
[![Downloads](https://img.shields.io/github/downloads/Yuri1986/Quasimorph-Mod-Manager/total?label=downloads)](https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases)
[![Build](https://img.shields.io/github/actions/workflow/status/Yuri1986/Quasimorph-Mod-Manager/build.yml?branch=main&label=build)](https://github.com/Yuri1986/Quasimorph-Mod-Manager/actions/workflows/build.yml)
[![Nightly](https://img.shields.io/github/actions/workflow/status/Yuri1986/Quasimorph-Mod-Manager/nightly.yml?branch=main&label=nightly)](https://github.com/Yuri1986/Quasimorph-Mod-Manager/actions/workflows/nightly.yml)
[![Platforms](https://img.shields.io/badge/platform-Windows%20%7C%20Linux-0078D4)](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Installation)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/)
[![Closed issues](https://img.shields.io/github/issues-closed/Yuri1986/Quasimorph-Mod-Manager?color=yellow)](https://github.com/Yuri1986/Quasimorph-Mod-Manager/issues?q=is%3Aissue+is%3Aclosed)
[![Last commit](https://img.shields.io/github/last-commit/Yuri1986/Quasimorph-Mod-Manager)](https://github.com/Yuri1986/Quasimorph-Mod-Manager/commits/main)
[![License: MIT](https://img.shields.io/github/license/Yuri1986/Quasimorph-Mod-Manager)](LICENSE)

QMM is a mod manager for [Quasimorph](https://store.steampowered.com/app/2059170/Quasimorph/) on Windows and Linux, made for copies of the game outside Steam, such as the GOG version.

![QMM's main window](docs/wiki/images/S01.png)

What it does:

- Downloads Quasimorph mods from the Steam Workshop (no Steam account needed) and from GitHub releases, and keeps them updated.
- Installs mods from archives and folders you downloaded yourself.
- Lets you choose which mods load and in what order, and sorts them by their dependencies.
- Keeps named mod lists you can switch between or share as a file.
- Updates itself when a new version is out.

**[Read the wiki](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki)** for installation, a first-run walkthrough and help.

## Download

Get the newest version from the [Releases page](https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases):

| System | File |
| --- | --- |
| Windows | `QuasimorphModManager-win-x64-Setup.exe` (installer) or `QuasimorphModManager-win-x64-Portable.zip` |
| Linux | `QuasimorphModManager-linux-x64.AppImage`, or `QMM-<version>-linux-x64.tar.gz` |

The installer, the portable zip and the AppImage update themselves when a new version is out. Details: [Installation](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Installation).

On Windows, SmartScreen may warn you the first time; see Warnings and license below.

## Help and feedback

- [Troubleshooting and FAQ](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Troubleshooting)
- [Report a bug or suggest an idea](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Reporting-issues)

## Contributing

QMM is C# / .NET 10 with Avalonia 12 and CommunityToolkit.Mvvm; tests use TUnit, Avalonia.Headless and Playwright. The product behaviour is specified in [docs/spec.md](docs/spec.md), and the engineering rules are in [CLAUDE.md](CLAUDE.md).

```sh
dotnet build QMM.slnx
dotnet test --solution QMM.slnx --treenode-filter "/*/*/*/*[(Category!=Live)&(Category!=E2E)]"
scripts/cleanup.sh   # or scripts/cleanup.ps1: dotnet format, required before every push
```

- The SDK is pinned in [global.json](global.json) (10.0.404, later patches allowed).
- On Linux without a desktop, prefix the test command with `xvfb-run -a`. Linux tests in Docker: `scripts/test-linux.sh`.
- End-to-end tests, command-line switches and test-only options: [docs/testing.md](docs/testing.md).
- The wiki's source is in [docs/wiki](docs/wiki): change it there in a pull request, not on the wiki itself.

## Warnings and license

- **Windows warning:** QMM isn't code-signed, so SmartScreen may say "Windows protected your PC". Click **More info**, then **Run anyway**. Download QMM only from the Releases page.
- **Mods** run code with the game's permissions. Install only mods you trust.
- **SteamCMD:** QMM doesn't include SteamCMD. When you click "Download SteamCMD", QMM downloads it from Valve's own server into a folder on your computer. SteamCMD is Valve's software under Valve's terms; QMM never redistributes it.
- **License:** [MIT](https://github.com/Yuri1986/Quasimorph-Mod-Manager/blob/main/LICENSE). QMM is a fan project, not made or endorsed by the game's developers or by Valve.
