# 000 — Scaffold report

2026-11-29 · branch `scaffold/initial` · plan: `claude-working-directory/plans/000-scaffold.md`

All verification ran in Claude's **cloud container** (Ubuntu 24.04 x64), not on a developer PC. Windows and
macOS are covered by the CI workflow only, which hasn't run yet (it will on the pull request).

## Verified

| Check | Result |
| --- | --- |
| `dotnet restore` + `dotnet build QMM.slnx` | 0 warnings, 0 errors (SDK 10.0.404, `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `AnalysisLevel=latest`) |
| `dotnet format QMM.slnx --verify-no-changes --severity info` | exit 0 |
| Cleanup (`dotnet format --severity info`) then `git diff --exit-code` | no diff |
| Default tests (`--treenode-filter "/*/*/*/*[(Category!=Live)&(Category!=E2E)]"`, under `xvfb-run`) | 9/9 passed: Unit 4, Integration 1, UI 1, WebScript 1, Smoke 2, E2E 0 (explicit) |
| `docker compose -f docker/compose.yaml run tests` | 6/6 passed, **with a local-only override** (see deviations) |
| E2E test runs when selected (`--treenode-filter "/*/*/*/*[Category=E2E]"`) | 1/1 passed |
| Live-only run (`[Category=Live]`, `-p:AllowNoTests=true`) | passes with zero tests selected |
| `.claude` hook, bash and PowerShell versions | reformats a misformatted `.cs` file; ignores non-`.cs` files |
| `close-worktree` skill, bash and PowerShell versions | sandbox repo: refuses a dirty worktree and an unmerged branch; closes a squash-merged and a merge-committed branch, removes folder and branch, fast-forwards main |
| All `.ps1` files | parse without errors (PowerShell 7 in the SDK image) |
| Smoke test | publishes the app self-contained single-file for the current RID, `--version` prints the SemVer, and the app starts with an empty temporary `--app-data`, opens the main window and exits 0 (`--exit-after-startup`) |

## Deviations from CLAUDE.md (and from the original brief)

1. **ReSharper command-line tools dropped** (the maintainer's decision): their licence is free but proprietary. Cleanup is
   `dotnet format` only. CLAUDE.md was changed accordingly: the cleanup section, the hook description, the folder tree
   (no `.config/dotnet-tools.json`, `.claude/skills/` added) and the `.slnx` check. ADR 0004. For the record,
   `jb cleanupcode` 2026.3.0.2 *did* accept a `.slnx` in the tool check.
2. **CLAUDE.md gained a worktree rule** (the maintainer's request): feature branches in worktrees, main folder only
   fast-forwarded, `close-worktree` skill after a merge.
3. **`QMM.slnx.DotSettings` holds no conflict settings**: no ReSharper/format conflict exists without ReSharper CLT.
   It has Rider's spelling dictionary words (Quasimorph, steamcmd, modprefs) and the reformat-only cleanup profile.
4. **Three command-line switches added to QMM.App** (`--version`, `--app-data`, `--exit-after-startup`), the minimum
   the spec's smoke test needs. `--app-data` is parsed and registered in DI but nothing reads it yet.
   They are now listed in a "Command line" section of `docs/spec.md`.
5. **"Headless" smoke = unattended real window.** The published app runs under Xvfb on Linux and on the desktop of
   the Windows/macOS runners. The shipped app doesn't reference Avalonia.Headless.
6. **Docker verification in this container used `claude-working-directory/scratch/compose.override.yaml`** (git-ignored):
   the container's egress proxy blocks Playwright's browser download and needs its own CA certificate. The override
   builds without the browser download (`INSTALL_PLAYWRIGHT_BROWSERS=false`), mounts the container's preinstalled Chromium
   and sets `QMM_CHROMIUM_EXECUTABLE`; the proxy CA was layered into a local copy of the SDK base image. The committed
   `compose.yaml` and Dockerfile are untouched by this and download Chromium normally (as on your PC and in CI).
7. **`QMM_CHROMIUM_EXECUTABLE`** (WebScript tests): an optional environment variable to use an existing Chromium
   instead of Playwright's download. Needed because the preinstalled Chromium here (build 1243) doesn't match
   Playwright 1.65.1 (build 1255).
8. **CI format and cleanup checks run on Linux only**, as planned. They briefly ran on all three OSes, but the result
   doesn't depend on the OS and they cost about 45 s on Windows.
9. **CI triggers on pull requests and on pushes to `main`** (maintainer, after the first run showed every check twice).
   CI caches the Docker image layers, NuGet packages and Playwright browsers (all within the free plan's 10 GB
   Actions cache), and each job has a 30-minute limit plus a 10-minute test-app timeout so a hang fails fast.
10. **Theme:** Avalonia 12.2's template defaults to `Fluent2Theme` (new package, only version 12.2.0). I used the
    established `FluentTheme`; switching is a one-line change.
11. **Test helper as a TUnit fixture:** `HeadlessSession` is a per-assembly `ClassDataSource` fixture rather than a
    static singleton, to respect "no static state".
12. **Zero-test exit code:** TUnit exits 8 when nothing matches the filter. `tests/Directory.Build.props` ignores it
    only for the E2E project and for runs with `-p:AllowNoTests=true` (nightly Live). Coverage
    (Microsoft.Testing.Extensions.CodeCoverage) is added to every test project there, so `--coverage` works solution-wide.
13. **Two rules added to CLAUDE.md** (the maintainer's request, before the repository goes public): code, tests, scripts and docs
    are machine-agnostic (no personal paths, drive letters, user names or locale assumptions), and static classes are
    minimized in favour of IoC-injected classes. Personal paths and mod details were removed from CLAUDE.md, the spec,
    the close-worktree skill, the plan and this report. `StartupOptionsParser`, the smoke `ProcessRunner` and the
    WebScript browser options became instance classes behind interfaces; the parser got unit tests.

No warning was suppressed beyond the CS1591 that CLAUDE.md allows, and `.editorconfig` is the unmodified
`dotnet new editorconfig` output. Note that its defaults include `insert_final_newline = false`, so C# files end
without a trailing newline.

## Package versions

| Package | Version |
| --- | --- |
| .NET SDK (global.json, `rollForward: latestPatch`) | 10.0.404 |
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter, Avalonia.Headless | 12.2.0 |
| Avalonia.Controls.WebView | 12.1.2 |
| CommunityToolkit.Mvvm | 8.4.2 |
| Microsoft.Extensions.DependencyInjection | 10.0.15 |
| TUnit, TUnit.Core, TUnit.Playwright | 1.88.0 |
| Microsoft.Playwright (via TUnit.Playwright) | 1.65.1 |
| NSubstitute | 6.2.0 |
| Microsoft.Testing.Extensions.CodeCoverage | 18.12.0 |
| Docker base image | mcr.microsoft.com/dotnet/sdk:10.0.404-noble |

## Open items

- **NovaWindows/Avalonia spike: not done.** Needed before E2E work (find a button by AutomationId and click it; else
  WinAppDriver). The nightly E2E job is a placeholder until then.
- **Heroic detection paths: unverified** (spec says they come from memory). Need a real Linux + Heroic install.
- **Native macOS build of Quasimorph: unverified.**
- **Repository name typo:** fixed. The maintainer renamed the repository to `Quasimorph-Mod-Manager` on 2026-11-29, and
  `ProductInfo.UpdateRepository` and the docs were updated.
- **macOS packaging:** The maintainer chose a `QMM.app` bundle (2026-11-29) and the spec now says so. `release.yml` still zips
  the single file for macOS; building the bundle is part of the release work.
- **CI hasn't run yet.** Windows and macOS builds, the Windows/macOS smoke tests (real windows on runners) and the
  osx-x64 smoke under Rosetta 2 are unverified until the first workflow run.
- **Weekly Steam markup check:** placeholder job only.
