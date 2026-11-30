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
