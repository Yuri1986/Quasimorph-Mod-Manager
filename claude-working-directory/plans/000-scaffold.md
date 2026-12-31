# 000 — Scaffold plan

2026-11-29 · status: **approved by the maintainer (2026-11-29) with these changes**, implemented on `scaffold/initial`:

- §3.1: ReSharper CLT dropped. Cleanup is `dotnet format` only; CLAUDE.md updated; no `.config/dotnet-tools.json`.
- §3.2: SDK 10.0.404 also installed in the cloud container (copied from the official image), not only Docker.
- §3.3–3.5: recommendations accepted.
- Added: worktree workflow and a `close-worktree` project skill (`.claude/skills/close-worktree/`).

See `claude-working-directory/reports/000-scaffold.md` for what was built and verified. The original plan follows.

Scope: the project skeleton only. No feature code beyond what is needed to build, launch and test.
Inputs read: `CLAUDE.md` (all), `docs/spec.md` (intro, Stack, Platform specifics, Rules, Release pipeline,
QMM self-update asset names, Application menu).

## 1. Where the tool checks ran

All checks ran in **Claude's cloud container** (Ubuntu 24.04.5 x64, behind an egress proxy), **not on a
developer PC**. Results describe this environment only. Nothing was run on a local working copy.

## 2. Tool check results

| Check | Result |
| --- | --- |
| .NET 10 SDK | Not preinstalled. Ubuntu apt gives SDK **10.0.115** (runtime 10.0.15). Microsoft's installer host (`builds.dotnet.microsoft.com`) is blocked here. The official image `mcr.microsoft.com/dotnet/sdk:10.0` (Ubuntu 24.04 based) ships SDK **10.0.404**. |
| Avalonia 12.x | Avalonia, Avalonia.Desktop, Avalonia.Headless, Avalonia.Themes.Fluent, Avalonia.Templates: **12.2.0** (latest). Templates install from the downloaded .nupkg (NuGet's search host is blocked; package downloads work). |
| Avalonia.Controls.WebView | Latest **12.1.2**, MIT, depends on Avalonia ≥ 12.0.0. No 12.2.x yet. No 11.x will be referenced. |
| TUnit | TUnit, TUnit.Templates, TUnit.Playwright: **1.88.0**. Templates install. No official `Avalonia.Headless.TUnit` package exists, so the custom helper is required (as CLAUDE.md says). |
| Playwright | Microsoft.Playwright latest **1.65.1** (TUnit.Playwright 1.88.0 depends on it). Browser downloads are blocked in this container; the preinstalled Chromium (build 1243) matches Playwright 1.63.0. |
| ReSharper CLT | JetBrains.ReSharper.GlobalTools **2026.3.0.2** installs as a local tool. **`dotnet jb cleanupcode <name>.slnx` works** (tested on a throwaway .slnx: exit 0, file reformatted, ~30 s). `--include="<file>"` also works with the .slnx. **No fallback needed; no .sln.** |
| dotnet format | `dotnet format <name>.slnx --verify-no-changes --severity info` works on .slnx. Note: it also fails (exit 2) on analyzer `info` diagnostics such as CA1822, not only on IDE style rules. |
| Docker | Client and daemon 29.9.3 work (daemon started manually). `sdk:10.0` pulls; inside it apt offers libwebkit2gtk-4.1-0 2.52.6, lib32gcc-s1 14.2.0, xvfb 21.1.12. |
| Other packages | CommunityToolkit.Mvvm **8.4.2**, Microsoft.Extensions.DependencyInjection **10.0.15** (latest 10.x; 11.0.0 exists, not used on .NET 10), Microsoft.Testing.Extensions.CodeCoverage **18.12.0**, NSubstitute **6.2.0**. |

## 3. Conflicts and decisions needed (please answer before I start)

1. **ReSharper CLT is free but not open source.** Licence: "License Agreement for ReSharper Command Line Tools" v1.3
   (proprietary, no charge). CLAUDE.md mandates it, while the brief says "only free and open-source tools". I read
   CLAUDE.md's explicit naming of it as your approval, and will record that in the cleanupcode ADR. Confirm, or tell me
   to drop it (cleanup would then be `dotnet format` only, which changes CLAUDE.md).
2. **SDK pin.** Proposal: `global.json` `"version": "10.0.404"`, `"rollForward": "latestPatch"`, matching the official
   SDK image and what `actions/setup-dotnet` installs. "Exact" pin alternative: `rollForward: "disable"`, which breaks
   as soon as your PC or a runner has 10.0.405. Consequence either way: this container only has 10.0.115, so I will run
   every local verification (build, format, cleanup, tests) **inside the `sdk:10.0.404` image**, not on the host.
3. **Smoke test needs three tiny app switches** (the minimum to make the spec's smoke test possible):
   `--version` (print the informational version, exit 0), `--app-data <path>` (override `<AppData>`), and
   `--exit-after-startup` (close once the main window has opened, exit 0). "Headless" here means unattended: on Linux the
   published binary runs under Xvfb, on Windows/macOS runners on their desktop. The alternative, bundling the
   Avalonia headless platform into the shipped app, adds a test dependency to production; I don't recommend it.
4. **Avalonia version skew.** Core Avalonia 12.2.0 with Avalonia.Controls.WebView 12.1.2. Supported by its dependency
   range, but a skew. Alternative: hold all Avalonia packages at 12.1.x. I propose 12.2.0 + WebView 12.1.2, referenced
   from QMM.App now so the 12.x pin and four-RID publish are proven on day one.
5. **Playwright browsers in Docker (this container only).** The image will install Chromium with
   `playwright install --with-deps chromium`. That download is blocked here, so for *my* verification I'll pass the
   preinstalled browsers in through an uncommitted `compose.override.yaml` (`PLAYWRIGHT_BROWSERS_PATH`). The committed
   `compose.yaml` stays standard. If the browser revision doesn't match Playwright 1.65.1, I'll report the WebScript
   test as unverified in Docker here rather than pin an older Playwright.

## 4. Other points from CLAUDE.md / spec vs. reality (no decision needed, FYI)

- **Spec inconsistency (not fixed, reported):** Stack says every target is "a single self-contained file", but
  self-update step 5 treats macOS as a `QMM.app` bundle. The scaffold's release.yml will publish macOS as a single file
  zipped, per the Release pipeline section; the `.app` bundle question stays open.
- **Hook cost:** `jb cleanupcode` loads the whole solution each run (~30 s on one tiny project, more on 10 projects),
  so the PostToolUse hook will add that delay to every `.cs` edit. Works as specified; just slow.
- **`dotnet test` on .NET 10 with Microsoft.Testing.Platform** needs `"test": { "runner": "Microsoft.Testing.Platform" }`
  in global.json. Added there.
- **Live/E2E exclusion:** TUnit has no built-in default exclusion by category. Live tests get `[Category("Live")]` and
  are excluded through the test filter in `scripts/`, `.claude/commands/` and CI. The E2E placeholder gets
  `[Explicit]` (TUnit runs it only when selected explicitly) plus `[Category("E2E")]`.
- `osx-x64` smoke tests on `macos-latest` (arm64) need Rosetta 2 on the runner; if it's missing, that one smoke step
  is reported, not skipped silently.
- `.gitignore` is replaced by `dotnet new gitignore` output (the current one is GitHub's VisualStudio template) plus
  `claude-working-directory/scratch/`.

## 5. Files to create

### Root
| File | Content |
| --- | --- |
| `global.json` | SDK pin (decision 2), `rollForward`, MTP test runner |
| `.editorconfig` | `dotnet new editorconfig`, unchanged |
| `.gitignore` | `dotnet new gitignore` + `claude-working-directory/scratch/` |
| `.gitattributes` | `* text=auto eol=lf`, `*.ps1 eol=crlf` |
| `Directory.Build.props` | `TargetFramework net10.0`, `Nullable enable`, `ImplicitUsings enable`, `EnforceCodeStyleInBuild true`, `TreatWarningsAsErrors true`, `AnalysisLevel latest`, `GenerateDocumentationFile true`, `NoWarn CS1591`, `LangVersion latest`, `Version 0.0.0-dev` |
| `Directory.Packages.props` | `ManagePackageVersionsCentrally true`, versions below |
| `QMM.slnx` | src + tests projects, solution folders `src`, `tests` |
| `QMM.slnx.DotSettings` | team-shared Rider settings; starts minimal, gains entries only for ReSharper/format conflicts (each reported) |
| `.config/dotnet-tools.json` | `jetbrains.resharper.globaltools` 2026.3.0.2 |
| `README.md` | what QMM is, build/test/cleanup commands, link to CLAUDE.md and docs/spec.md |
| `LICENSE` | existing MIT, kept (confirmed by the maintainer) |

### src
| Project | SDK / type | References | Packages |
| --- | --- | --- | --- |
| `src/QMM.Core/QMM.Core.csproj` | classlib | none | none |
| `src/QMM.Platform/QMM.Platform.csproj` | classlib | QMM.Core | none (OS folders added with features) |
| `src/QMM.App/QMM.App.csproj` | WinExe, Avalonia | QMM.Core, QMM.Platform | Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Controls.WebView, CommunityToolkit.Mvvm, Microsoft.Extensions.DependencyInjection |

QMM.App files: `Program.cs` (entry, parses the three switches from decision 3), `App.axaml/.cs`,
`CompositionRoot.cs` (builds the `ServiceProvider`), `Views/MainWindow.axaml/.cs`,
`ViewModels/MainWindowViewModel.cs` (`ExitCommand` through an injected `IApplicationLifetimeService`),
`Services/IApplicationLifetimeService.cs` + implementation, `Startup/StartupOptions.cs` (parsed switches),
`Assets/` (app icon placeholder later; empty `.gitkeep` now). Menu: File (Settings, Run first-run wizard, Exit),
Mods (11 items), Game (3), Help (3), exactly as the spec table; every `MenuItem` has an
`AutomationProperties.AutomationId` (e.g. `Menu.File.Exit`); only Exit is bound.

### tests (all TUnit, `OutputType Exe`)
| Project | References | Packages | The one test |
| --- | --- | --- | --- |
| `QMM.Tests.Common` | QMM.App | TUnit.Core, Avalonia.Headless, Avalonia.Themes.Fluent | — (helper: `HeadlessSession` starting one `HeadlessUnitTestSession` per assembly, `RunOnUiThread(...)`) |
| `QMM.Tests.Unit` | QMM.Core, Common | TUnit, NSubstitute, CodeCoverage | trivial Core test (`AppInfo.ProductName == "QMM"`, a one-line constant in Core) |
| `QMM.Tests.Integration` | QMM.Core, Common | TUnit, CodeCoverage | write and read back a file in a temp folder, folder deleted after |
| `QMM.Tests.Smoke` | Common | TUnit | published app (env `QMM_SMOKE_APP`, else `dotnet publish` for the current RID in `[Before(Assembly)]`) runs `--version`, and runs with an empty temp `--app-data` + `--exit-after-startup`, exit code 0 |
| `QMM.Tests.UI` | QMM.App, Common | TUnit, Avalonia.Headless | headless `MainWindow` opens and shows the four menus |
| `QMM.Tests.WebScript` | Common | TUnit, TUnit.Playwright | Chromium loads `about:blank` / an empty HTML fixture |
| `QMM.Tests.E2E` | Common | TUnit | placeholder, `[Explicit]` + `[Category("E2E")]` |

Empty `Fixtures/` in Integration and WebScript get a `.gitkeep`.

### Package versions (Directory.Packages.props)
Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent / Avalonia.Headless **12.2.0**; Avalonia.Controls.WebView
**12.1.2**; CommunityToolkit.Mvvm **8.4.2**; Microsoft.Extensions.DependencyInjection **10.0.15**; TUnit /
TUnit.Core / TUnit.Playwright **1.88.0**; Microsoft.Playwright **1.65.1** (via TUnit.Playwright);
NSubstitute **6.2.0**; Microsoft.Testing.Extensions.CodeCoverage **18.12.0**.
Tool: JetBrains.ReSharper.GlobalTools **2026.3.0.2**.

### .claude/
- `settings.json`: allow `dotnet build|test|restore|format|publish|tool restore|jb *`, `git status|diff|log|add|commit|branch|checkout`,
  `docker compose *`, `scripts/*`; deny `git push --force*`, `rm -rf /*`, reading `.env*`. PostToolUse hook on
  `Edit|Write|MultiEdit` → `.claude/hooks/cleanup-changed-file.sh` (POSIX) with a `pwsh` fallback to the `.ps1`;
  the script reads the hook JSON from stdin, exits unless the path ends in `.cs`, then runs `dotnet jb cleanupcode
  QMM.slnx --profile="Built-in: Full Cleanup" --include=<file>` and `dotnet format QMM.slnx --severity info --include <file>`.
- `hooks/cleanup-changed-file.ps1`, `hooks/cleanup-changed-file.sh`
- `commands/cleanup.md`, `test-all.md`, `test-linux.md`, `release-check.md`

### claude-working-directory/
`plans/000-scaffold.md` (this file), `reports/.gitkeep` (then `reports/000-scaffold.md`), `scratch/` (ignored).

### scripts/
`cleanup.ps1/.sh` (whole-solution jb cleanup, then `dotnet format --severity info`), `test-linux.ps1/.sh`
(`docker compose -f docker/compose.yaml run --rm tests`), `install-git-hooks.ps1/.sh` (pre-commit hook running
`dotnet format --verify-no-changes --severity info`; optional).

### docker/
- `linux-test.Dockerfile`: `FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble`; apt `xvfb xauth libwebkit2gtk-4.1-0
  lib32gcc-s1` + Avalonia's X11/fontconfig deps; restore tools; Playwright Chromium with deps.
- `compose.yaml`: service `tests`, repo mounted at `/src`, NuGet cache volume, runs `xvfb-run` + the default test
  filter (Unit, Integration, UI, Smoke, WebScript; no Live/E2E).

### .github/workflows/
- `ci.yml`: on `pull_request` and `push`. Matrix `windows-latest`, `macos-latest` (setup-dotnet from global.json), and
  `ubuntu-latest` running inside the image built from `docker/linux-test.Dockerfile`. Steps: restore, build,
  `dotnet format --verify-no-changes --severity info`, `dotnet tool restore` + whole-solution cleanup + `git diff
  --exit-code`, tests without Live/E2E. Cleanup runs once (Linux job) to save time, since its result is OS-independent.
- `nightly.yml`: cron + manual; Live-category tests and E2E (explicit) tests; a placeholder `steam-markup-check` job
  (weekly cron condition, `echo` only).
- `release.yml`: on tag `v*.*.*`; matrix win-x64 (windows), linux-x64 (ubuntu), osx-arm64 + osx-x64 (macos);
  `dotnet publish -c Release -r <rid> --self-contained -p:PublishSingleFile=true -p:Version=<tag without v>`;
  smoke tests against the output; package as `QMM-<version>-win-x64.zip`, `-linux-x64.tar.gz`, `-osx-arm64.zip`,
  `-osx-x64.zip`; a final job generates `SHA256SUMS.txt` and creates the release with `gh release create`
  (`--prerelease` when the tag has a `-`).

### docs/
- `solid-exceptions.md`: empty table (Date | Class | Principle | Reason | Approved by).
- `decisions/0001-slnx-solution-format.md`, `0002-avalonia-12-open-source-webview.md`,
  `0003-tunit-with-custom-headless-helper.md`, `0004-cleanupcode-on-slnx.md` (includes the licence note from §3.1).

## 6. Verification (before delivery)
Inside the `sdk:10.0.404` image: restore + build with zero warnings; `dotnet format --verify-no-changes --severity
info`; whole-solution cleanup leaves `git diff` empty; all default tests pass; then
`docker compose -f docker/compose.yaml run tests` passes. Anything that can't pass: stop and report, no rule weakened.

## 7. Delivery
Small logical commits on `scaffold/initial`, push, PR to `main`, report in
`claude-working-directory/reports/000-scaffold.md` with the open items (NovaWindows spike, Heroic paths, native macOS
build, repository name typo "Qusimorph", the macOS bundle inconsistency above).
