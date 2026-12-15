# Building and testing QMM

How to build QMM, run its tests (including the end-to-end scenarios) and the command-line switches that tests use.
The product behaviour is in [spec.md](spec.md), the engineering rules in [CLAUDE.md](../CLAUDE.md), and the CI
groups in ADR 0011 ([decisions/](decisions/)).

## Build and test

Requires the .NET SDK pinned in [global.json](../global.json) (10.0.404, later patches allowed).

```sh
dotnet build QMM.slnx
dotnet test --solution QMM.slnx --treenode-filter "/*/*/*/*[(Category!=Live)&(Category!=E2E)]"
```

- WebScript tests need Playwright's Chromium and WebKit once:
  `pwsh tests/QMM.Tests.WebScript/bin/Debug/net10.0/playwright.ps1 install chromium webkit`
  (`QMM_SKIP_WEBKIT=1` skips the WebKit runs where WebKit can't be installed).
- On Linux without a desktop, prefix the test command with `xvfb-run -a`.
- Linux tests in Docker (also on Windows with Docker Desktop): `scripts/test-linux.sh` or `scripts/test-linux.ps1`.
- Live tests (`Category=Live`) call the real Steam and GitHub. The GitHub release lookup is anonymous unless
  `QMM_TEST_GITHUB_TOKEN` holds a token; CI sets it to the built-in Actions token, so a runner's shared anonymous
  limit (60 requests an hour per IP) can't fail it. Locally a token is optional: a fine-grained token with public
  repositories read-only access is enough. Keep it in an environment variable or your OS secret store, never in a
  committed file.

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
| `--app-data <path>` | Uses `<path>` as QMM's data folder instead of the platform's (portable use, tests); see the spec's `<AppData>` layout. |
| `--exit-after-startup` | Exits as soon as the main window has opened (smoke tests). |
| `--update-feed <folder or URL>` | Test only: a Velopack copy updates from this feed instead of GitHub, for this run. |
| `--github-api <URL>` | Test only: GitHub requests go to this base address (the E2E fake GitHub), for this run. |
| `--webview-debug-port <port>` | Test only: the Windows Workshop browser serves the DevTools Protocol on this port. |

## Wiki

The user wiki's source is [docs/wiki](wiki): one Markdown file per page (the file name is the page name, with
hyphens for spaces), `_Sidebar.md` and the screenshots in `images/`. Change it in a pull request; when it reaches
`main`, `.github/workflows/wiki.yml` copies the folder to the GitHub wiki, replacing what is there. Links between
pages use the full wiki address (`https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/<Page>`), images the
relative path `images/<file>`. The Build workflow checks both with `scripts/ci/check-wiki-links.sh`.
