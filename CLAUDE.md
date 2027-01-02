# QMM — Engineering rules (CLAUDE.md)

Nov 29, 2026

This document is the content of `CLAUDE.md` at the repository root: the binding engineering rules for Claude Code. The product behaviour lives in the companion doc, *QMM — Product spec* (`docs/spec.md`).

## About QMM

QMM is a cross-platform (Windows, Linux) Avalonia app that installs and updates Quasimorph mods from the Steam Workshop (through SteamCMD), from GitHub and from local archives, for non-Steam copies of the game. macOS is not a target (ADR 0009).

- **Product spec:** `docs/spec.md` (stack, verified facts, features, platform details, acceptance tests). Read the sections relevant to your task before changing behaviour, and update the spec in the same change when behaviour changes.
- **Working files:** put plans in `claude-working-directory/plans/`, reports in `claude-working-directory/reports/`, and throwaway output in `claude-working-directory/scratch/` (git-ignored).
- **Approved by the maintainer (2026-11-29):** the folder structure below, and the free UI-testing tool set (TUnit, Avalonia.Headless, Playwright, Appium with the NovaWindows driver, WinAppDriver as the fallback).

## Repository and solution

The code lives in **https://github.com/Yuri1986/Quasimorph-Mod-Manager** as one `QMM.slnx` solution that opens in JetBrains Rider.

- Default branch `main`. Work on feature branches with pull requests.
- **Worktrees:** each feature branch gets its own `git worktree` folder. The main folder (the first entry of `git worktree list`) always stays on `main` and is only fast-forwarded. After a branch's pull request is merged, run the `close-worktree` skill (`.claude/skills/close-worktree/`): it removes the worktree folder and its branch, and fast-forwards the main folder to the newest pushed `main`.
- **Solution: `QMM.slnx`** (the XML solution format, and the .NET 10 default). Commit the team-shared Rider settings file that Rider creates next to the solution (`QMM.slnx.DotSettings`). Don't commit `.idea/` user files.
- Don't add a `.sln` without the maintainer's approval. `dotnet format` and `dotnet test` work directly on `QMM.slnx`.
- Use central package management (`Directory.Packages.props`), a shared `Directory.Build.props`, and a `global.json` that pins the .NET 10 SDK.

## Code navigation: CodeGraph

Claude Code sessions navigate classes, callers and implementations through **CodeGraph** (`colbymchenry/codegraph`, MIT; `docs/decisions/0018-codegraph-for-code-navigation.md`). It parses the C# code into a local SQLite graph and serves it over MCP (`codegraph_explore`) and the `codegraph` CLI (`callers`, `callees`, `implementations`, `impact`, `affected`).

- **One-time setup per machine:** install the CLI (`npm i -g @colbymchenry/codegraph`, or the install script from its README), then run `codegraph init` in each worktree. The index lives in `.codegraph/` (git-ignored) and a file watcher keeps it current while a session runs; `codegraph sync` catches up by hand. Claude Code cloud sessions do this themselves through the `SessionStart` hook `.claude/hooks/session-start.sh`.
- The repository commits only machine-agnostic wiring: `.mcp.json` (the MCP server), `.claude/settings.json` (permission, telemetry off, a `UserPromptSubmit` hook that does nothing when the CLI is missing) and `.claude/CLAUDE.md` (usage note). Sessions without CodeGraph installed work as before.
- Prefer it over grep for structural questions (who implements `IModSource`, what calls `ModInstaller`, what a change affects). It reads code; it doesn't replace building and testing.

## Folder structure

The four required top-level folders are `.claude`, `claude-working-directory`, `src` and `tests`. Approved by the maintainer on 2026-11-29.

```
/
├─ .claude/                         Claude Code project config (committed)
│  ├─ settings.json                 permissions + hooks (see below)
│  ├─ CLAUDE.md                     CodeGraph usage note, written by `codegraph install` (marker-fenced)
│  ├─ commands/                     slash commands: cleanup.md, test-all.md, test-linux.md, release-check.md
│  ├─ hooks/                        hook scripts: cleanup-changed-file.ps1 / .sh, session-start.sh (cloud only: CodeGraph)
│  └─ skills/                       project skills, e.g. close-worktree (after a merge)
├─ claude-working-directory/        Claude's working files
│  ├─ plans/                        implementation plans, one per feature (committed)
│  ├─ reports/                      test/cleanup/investigation reports worth keeping (committed)
│  └─ scratch/                      throwaway files, downloads, temp output (git-ignored)
├─ src/
│  ├─ QMM.Core/                     domain + services and every interface: mods, sources, installer, prefs, updates. No UI, no OS calls.
│  ├─ QMM.Platform/                 implementations of Core's ITrash, IGameLocator, ... One top folder per OS (+ Shared/).
│  └─ QMM.App/                      Avalonia MVVM, per concern: <Concern>/Views, ViewModels, Services, ...; Assets/workshop.js,
│                                   composition root (Program.cs, App.axaml)
├─ tests/
│  ├─ QMM.Tests.Common/             fakes (IFileSystem, IClock, HTTP), builders, the TUnit + Avalonia headless helper
│  ├─ QMM.Tests.Unit/
│  ├─ QMM.Tests.Integration/        + Fixtures/ (sample mods, archives, recorded API responses)
│  ├─ QMM.Tests.Smoke/
│  ├─ QMM.Tests.UI/                 headless Avalonia + golden screenshots per OS
│  ├─ QMM.Tests.WebScript/          Playwright + trimmed Steam page fixtures
│  └─ QMM.Tests.E2E/                Appium (Windows), nightly
├─ docker/
│  ├─ linux-test.Dockerfile
│  └─ compose.yaml
├─ docs/
│  ├─ spec.md                       full product spec (features, verified facts, acceptance tests)
│  ├─ solid-exceptions.md
│  ├─ testing.md                    building, tests, E2E set-up, command-line switches
│  ├─ wiki/                         the user wiki's source, published to the GitHub wiki by wiki.yml
│  └─ decisions/                    short ADRs for notable choices
├─ scripts/                         cleanup.ps1/.sh, test-linux.ps1/.sh, install-git-hooks.ps1/.sh
├─ .github/workflows/               CI groups (ADR 0011, 0013): build.yml (PR, push to main), nightly.yml (also
│                                   publishes the developer build), release.yml, health.yml (daily), post-release.yml, full-suite.yml
│                                   (on demand), codeql.yml (PR, push to main, daily; ADR 0023), watchdog.yml (ADR 0017),
│                                   moderation.yml (ADR 0020),
│                                   wiki.yml (docs/wiki to the GitHub wiki); reusable: e2e.yml,
│                                   packages.yml, linux-docker.yml
├─ .github/                         also CODEOWNERS, pull_request_template.md, dependabot.yml (ADR 0022), ISSUE_TEMPLATE/
├─ CLAUDE.md                        short: engineering rules + pointer to docs/spec.md
├─ .mcp.json                        project MCP servers: CodeGraph (ADR 0018)
├─ QMM.slnx  QMM.slnx.DotSettings
├─ Directory.Build.props  Directory.Packages.props  global.json
├─ .editorconfig                    `dotnet new editorconfig`, with one approved change (see Code style)
├─ .globalconfig                    unused usings fail the build in every project (ADR 0021)
├─ .gitignore  .gitattributes       gitattributes: `* text=auto eol=lf`, `*.ps1 eol=crlf`
└─ README.md  LICENSE
```

- **`.claude/settings.json` hook:** a `PostToolUse` hook on `Edit|Write|MultiEdit` runs `.claude/hooks/cleanup-changed-file` for `.cs` files (`dotnet format` on that file). Cleanup then happens automatically instead of relying on the agent remembering. CI still checks it.
- `claude-working-directory/scratch/` is in `.gitignore`. `plans/` and `reports/` are committed, so the reasoning behind changes stays in history.

### Folders inside projects (maintainer, 2026-11-29)

Namespaces always match folders (the default `.editorconfig` rule `dotnet_style_namespace_match_folder`).

**`src` projects** are split by concern (`AppData/`, `Storage/`, `Processes/`, ...). Each concern folder holds only the subfolders it needs:

- `Abstractions/`: interfaces.
- `Models/`: DTOs, records, enums, options and data-store classes.
- `Services/`: service classes (implementations).
- `Exceptions/`: exception types.

A project root holds only the `.csproj`, IDE files, manifests and settings or package files (`app.manifest`, `.json`, `.xml`), plus these code files: `ProductInfo` in QMM.Core, and `Program.cs` and `App.axaml(.cs)` in QMM.App (maintainer, 2026-12-06). Every other code file belongs in a folder.

- **DI registrations** (`XxxServiceCollectionExtensions` with the `AddQmmXxx()` methods) go in a `DependencyInjection/` folder: `QMM.Core/DependencyInjection/`, `QMM.App/DependencyInjection/` (also `CompositionRoot`), and `QMM.Platform/Shared/DependencyInjection/`, because registration code runs unchanged on every OS. One folder, not per concern, because one registration often covers several concerns.

- **QMM.Core** declares every interface, including those implemented per OS, because Core can't reference Platform.
- **QMM.Platform** is split by OS first: `Windows/`, `Linux/`, and `Shared/` for code that runs unchanged on every OS. Inside each, the concern structure repeats as needed, for example `Linux/AppData/Services/LinuxAppDataLocation.cs`.
- **QMM.App** is MVVM. Each concern folder adds `Views/` and `ViewModels/` next to the folders above, for example `Shell/Views/MainWindow.axaml` and `Shell/ViewModels/MainWindowViewModel.cs`.
- **QMM.Tests.Common** has no tests, so it follows the `src` layout (`Storage/Services/FakeFileSystem.cs`).

**Test projects** are split by concern, then by scenario, using `When...` / `For...` / `Should...` folders and classes:

- `<Concern>/When<Something happens>/For<Subject or case>.cs`, whose test methods state the expected outcome, or
- `<Concern>/When<Something happens>/Should<Outcome>.cs` (or a further `For.../Should....cs` level), whichever groups more tests together.
- Examples: `Storage/WhenLoadingJsonFile/ForCorruptFile.cs`, `Time/WhenReadingSystemClock/ShouldReturnCurrentUtcTime.cs`.
- Test classes in different folders may share a name (`ForCorruptFile` under loading and saving); the namespace keeps them apart.
- Shared test data and base classes sit in the concern folder (`Storage/SampleDocument.cs`, `Storage/JsonFileStoreTestBase.cs`). Non-test helpers of a test project go under `Support/` with the `src` layout (`Support/Services/PublishedApp.cs`).

## Machine-agnostic code

Code, tests, scripts, docs and committed configuration must work on any machine and must not describe a particular one. The repository is public.

- No absolute paths, drive letters, user names, home folders or machine names. Derive paths from settings, game detection, well-known OS folders (`Environment.GetFolderPath`, XDG variables), the repository root or temp folders.
- No assumptions about locale, language, time zone, path separator, line endings or case sensitivity of the file system. Use `Path.Combine`, invariant culture for parsing and formatting machine data, and UTC for stored times.
- No personal data of the maintainer in files, commits, pull requests or issues: no real name, email address, or links to Claude projects and sessions. Write "the maintainer".
- Examples in docs use placeholders (`<game folder>`, `<main folder>`), never a real person's paths, installs or mod lists.
- Tests create what they need in temp folders and never depend on files outside the repository, unless they are `[Category("Live")]`.
- Machine-specific values (local paths, tokens) go in git-ignored files such as `.claude/settings.local.json` or `claude-working-directory/scratch/`.

## Code style: default .editorconfig, strictly enforced

The `.editorconfig` stays as `dotnet new editorconfig` creates it, with one approved change, and CI fails on every rule in it down to `suggestion` level.

- Generate it with **`dotnet new editorconfig`** and commit it unchanged apart from the approved change below. Don't edit its rules or severities without the maintainer's approval.
- **The one approved change** (maintainer, 2026-12-06): `csharp_style_prefer_primary_constructors = false:suggestion`, because the code uses no primary constructors (see "No primary constructors" below). Without it `dotnet format` folds explicit constructors back into primary ones.
- The defaults set most style rules to `suggestion` or `silent`, which on their own would never fail a build. "Strictly enforced" therefore means:
  - `Directory.Build.props`: `EnforceCodeStyleInBuild=true`, `TreatWarningsAsErrors=true`, `AnalysisLevel=latest`, `Nullable=enable`, `GenerateDocumentationFile=true` (IDE0005, unused usings, needs it). Suppress CS1591 (missing XML docs) unless the maintainer wants docs everywhere.
  - CI runs **`dotnet format --verify-no-changes --severity info`**, which fails the build on every `.editorconfig` rule down to `suggestion` level, without changing the file.
  - An unused using is a build error in every project (maintainer, 2026-12-12): the repository-root `.globalconfig` sets `dotnet_diagnostic.IDE0005.severity = warning`, which `TreatWarningsAsErrors` makes an error, because the default `.editorconfig` leaves IDE0005 hidden (`docs/decisions/0021-unused-usings-fail-the-build.md`).
- Every change must pass both locally before it's pushed.

## Code cleanup with dotnet format, mandatory for every C# file

Every `.cs` file goes through `dotnet format`, and CI rejects any file that would still change. Only free and open-source tools are used, so JetBrains' ReSharper command-line tools (free, but proprietary) are not part of the toolchain (maintainer, 2026-11-29; see `docs/decisions/0004-cleanup-with-dotnet-format.md`).

- **After creating or changing any `.cs` file, run:** `dotnet format QMM.slnx --severity info --include <changed files>`. The `.claude` hook does this automatically.
- `dotnet format` reads `.editorconfig`, which stays as described under "Code style". Rider also reads `.editorconfig`; if Rider's own cleanup ever disagrees with `dotnet format`, settle it in `QMM.slnx.DotSettings`, never in `.editorconfig`, and tell the maintainer which setting was added. `dotnet format` is the arbiter.
- **CI check:** run `dotnet format QMM.slnx --severity info` on the whole solution, then `git diff --exit-code`. Any diff fails the build.
- Provide `scripts/cleanup.ps1` and `scripts/cleanup.sh` that run it, plus an optional git pre-commit hook installer.

## SOLID, with exceptions only by the maintainer's permission

All code follows SOLID. Any exception needs the maintainer's approval before the code is written.

- **S — single responsibility:** one reason to change per class. Views hold no logic. View models orchestrate. Services do one job (`SteamCmdClient`, `WorkshopApiClient`, `GitHubReleaseClient`, `ModInstaller`, `ModPrefsStore`, `ArchiveExtractor`, ...).
- **O — open/closed:** new mod sources are added by implementing `IModSource` (Workshop, GitHub, Archive) without editing the installer. Per-OS behaviour is added through `IPlatform*` implementations.
- **L — Liskov substitution:** every implementation honours its interface contract. No `NotSupportedException` in a subtype where callers expect behaviour.
- **I — interface segregation:** small interfaces (`ITrash`, `IGameProcessDetector`, `IGameLocator`, `IClock`, `IFileSystem`), not one big `IPlatform`.
- **D — dependency inversion:** everything depends on abstractions and is composed in one composition root (`Microsoft.Extensions.DependencyInjection`). No `new` of services inside other services, and no static state. Wrap the file system, time, HTTP and processes behind interfaces so they can be tested.

**Minimize static classes.** Whatever an injected class can do is done by a class registered in the IoC container and injected through its interface, so it can be replaced in tests. Static classes and static members are allowed only for:

- the entry point (`Program`) and the composition root, which create the container;
- constants and `static readonly` values with no behaviour (for example `ProductInfo`);
- extension methods that only adapt syntax and hold no logic worth replacing;
- parsing factories on a value type (`SemanticVersion.TryParse`), like the framework's own `int.TryParse`;
- statics a framework requires (for example Avalonia's `BuildAvaloniaApp`, or the headless test app builder).

Where code runs before the container exists (argument parsing in `Program`), use an instance of the interface's implementation directly rather than a static helper. Any other static class is a SOLID exception and needs the maintainer's approval.

**Service lifetimes** (maintainer, 2026-11-29). Choose by what the class holds:

- **Transient:** classes with no shared state and nothing to dispose (`SystemClock`, `JsonFileStore<T>`, view models, wrappers around static OS APIs). This is the default.
- **Singleton:** only classes that keep state (settings, caches, values computed once such as the version or `<AppData>` paths, queues), hold a disposable resource (anything `IDisposable` / `IAsyncDisposable`, clients, streams, watchers, timers), or are inefficient to create and destroy over and over (maintainer, 2026-12-06). Everything else is transient. A disposable is never transient, because disposing it per resolve is costly and a transient disposable resolved from the root is only disposed when the app exits.
- **State that belongs to one owner** (maintainer, 2026-12-07): a small object whose state must not be shared between its users is not a singleton, because a singleton would be shared and wrong. Two shapes are allowed. If it holds nothing to dispose, register it transient, so each object that takes it gets and keeps its own (`IExclusiveGate` in each window opener, `IDebouncer` in each settings form). If it is disposable or needs a callback from its owner, the owner creates it through a small transient factory and disposes it itself (`ModDetailsViewModel`, `LibraryScanCoordinator`); it is not registered in the container.
- Objects created outside the container are registered as instances (`services.AddSingleton(instance)`, for example the parsed startup options or Avalonia's application lifetime); the container doesn't dispose them.
- HTTP goes through `IHttpClientFactory` (a singleton that pools handlers). A singleton API client takes the factory and calls `CreateClient` per request instead of keeping one `HttpClient`, so handler rotation (DNS changes) keeps working.
- Scoped isn't used (the desktop app has no scopes).
- `CompositionRootTests` fails when a QMM type that implements `IDisposable` or `IAsyncDisposable` is registered as transient.

**No primary constructors** (maintainer, 2026-12-06). Classes and structs declare an explicit constructor that null-checks each injected reference dependency (`ArgumentNullException.ThrowIfNull`) and assigns `private readonly` fields. Test code needs no null checks. Positional records are fine.

**One type per file** (maintainer, 2026-11-29). Each class, record, struct, interface and enum lives in its own file named after it. The only exception is a private nested type used solely by its containing class (and only ever going to be).

**Exceptions:** when a SOLID principle can't reasonably be followed, **stop and ask the maintainer before writing the code.** Give the class, the principle, why, and the alternative considered. Record each approved exception in `docs/solid-exceptions.md` (date, class, principle, reason, "approved by the maintainer") and mention its entry in a code comment on the class. Unapproved violations aren't merged.

Avalonia code-behind that only wires the view to its view model (`InitializeComponent`, needed event hookups) is not an exception.

## Guardrails checked by the build and the tests

Four checks catch what two code reviews found that prose rules had not prevented (2026-12-08; `docs/decisions/0019-guardrail-checks.md`). Each is a tripwire, not a target: when one fails, fix the design, and if that isn't reasonable ask the maintainer before adding an allow-list entry or a suppression. Don't split a class into forwarding pieces only to pass a check.

- **Banned APIs** (build, `src/BannedSymbols.txt`): `File`, `Directory`, `FileInfo`, `DirectoryInfo`, `DateTime.Now` and its relatives, `Process.Start`, `new HttpClient`, `Environment.GetEnvironmentVariable(s)` and `Thread.Sleep` don't compile in `src`. Use the injected abstraction the error message names. RS0030 is suppressed only in the class that implements the abstraction, or around a call into a third-party API that demands the banned type (`VelopackUpdateSourceFactory`), each with a comment.
- **Dependency direction** (`Architecture` tests, by the types named in signatures; method bodies are not seen, so reviews still look): Core references no Avalonia, Platform or App; Platform references no Avalonia or App; `Windows` and `Linux` code don't reference each other; a service references no view, and view models only of its own concern; models reference no services, view models or views. The few exceptions that exist today are listed in the test.
- **Constructor size**: a non-private constructor with more than 10 parameters fails, positional records included. Classes over the limit today are listed with their current count as a ceiling that may only go down.
- **Equality**: a non-record type that overrides `Equals(object)` has a sample pair in the equality test (equal values built from different input), which must be equal both ways and hash alike.

## Rules the reviews added

These have no automatic check, so reviews look for them (maintainer, 2026-12-08).

- **A store never writes over what it couldn't read.** A read that failed or was cancelled doesn't count as loaded. The store stays read-only for the run, or repeats the read, and reports the problem.
- **No flags or text codes in signatures.** No `bool` parameter that switches behaviour, no string that stands for a choice, no tuple across a class boundary. Use an enum or a small record. A result that is "this or that" is a type that says which.
- **"No change" is explicit.** Return a value that says so (`null`, an enum, a result record). Never infer it from reference identity or by comparing texts.
- **Cancellation.** Clean-up sits in one `finally` and runs on every exit path. `OperationCanceledException` is never swallowed or turned into another error. An exception that wraps another keeps it as the inner exception.
- **Events.** Subscribe with a named handler and unsubscribe in `Dispose`, unless both objects live as long as the app.
- **One home per fact.** An address grammar, a file-name rule, a default name or a comparison rule lives in one place and is asked there. Paths compare through `IAppDataLocation.PathComparison`; a deliberate exception (Player.log folder names ignore case on every OS) carries a comment with its reason.
- **Refactoring commits change no behaviour.** Log entries, the order of operations and the moment a value is read count as behaviour. A move or split is its own commit, and a behaviour change is a separate one with its test and spec update.

## Async: ConfigureAwait(false) in library code

Every `await` in `QMM.Core` and `QMM.Platform` uses `.ConfigureAwait(false)`, and the build fails without it (maintainer, 2026-12-06; `docs/decisions/0016-configureawait-in-library-code.md`).

- Enforced by analyzer CA2007 through a `.globalconfig` next to each of the two project files, so `.editorconfig` stays as it is. `QMM.App` and the tests are not covered: view models need the UI context.
- The consequence: after its first await, Core and Platform code runs on pool threads. Everything they call back into in `QMM.App` (events, `IProgress<T>`, prompts, option-change handlers) goes to the UI thread through `IUiDispatcher` (`Post` or `InvokeAsync`). Dialogs do this inside `IDialogService`.
- Values a Core method needs from view models are read on the UI thread before the call, not inside a lambda that Core runs later.
- Work that blocks (recursive file copies and deletes, process lists) runs on the pool (`Task.Run`) inside the service that does it, so no caller can run it on the UI thread by accident.

## Logging

Every class that logs gets an `ILogger<T>` injected (`Microsoft.Extensions.Logging`). The behaviour (folder, one file per start, size limit, retention, settings) is in the spec's "Logging" section.

- No static loggers: no Serilog `Log.Logger`, no static `ILogger` fields. Serilog is configured in the composition root with `new LoggerConfiguration()` and handed to `AddSerilog(logger, dispose: true)`.
- Use message templates with named placeholders (`"Installed {ModFolder}"`), never string interpolation, so entries stay structured (CA2254 checks this).
- Levels: `Debug` for detail useful only when diagnosing, `Information` for user-visible actions and their results (install, update, remove, settings changes), `Warning` for recoverable problems (a network check failed, a selector found nothing), `Error` for a failed operation, `Critical` for a crash.
- Log an exception once, where it is handled, with the exception object as the first argument. Don't log and rethrow.
- Never log secrets (the GitHub token, cookies, authorization headers). Paths and mod names are fine.
- Tests assert on logging through a fake logger (`FakeLogger` from `Microsoft.Extensions.Diagnostics.Testing`, MIT) or NSubstitute, never by reading log files, except integration tests of the file sink, rollover and retention, which use a temp folder.

## Tests: TUnit

All automated tests use TUnit, split into unit, integration and smoke projects, and every bug fix comes with a test that fails without it.

- Framework: **TUnit**, on Microsoft.Testing.Platform. Assertions with `TUnit.Assertions`. Mocks with NSubstitute (or hand-written fakes).
- **Unit** (`QMM.Tests.Unit`): Core and view models, with no I/O. Fakes for `IFileSystem`, `IClock`, HTTP (`HttpMessageHandler` stubs) and processes. Most tests live here: manifest parsing, folder naming and sanitizing, ID detection, topological sort, update comparison, asset-pattern matching, zip-slip checks, settings validation, the guard.
- **Integration** (`QMM.Tests.Integration`): a real file system in temp folders (safe swap, rollback, trash fallback, `modprefs.json` backups), real archive extraction, and a recorded-HTTP replay for the Steam and GitHub APIs. Tests that need live network or a real SteamCMD carry `[Category("Live")]`, are excluded by default, and run nightly in CI.
- **Smoke** (`QMM.Tests.Smoke`): the published binary for each RID starts, shows the main window with an empty temporary app-data folder and no game (headless), and exits cleanly. It also runs `--version`. These run on every release build, before assets are uploaded.
- Coverage is reported (Microsoft.Testing.Extensions.CodeCoverage) but not gated.

## Cross-platform testing

Linux and Windows are tested on GitHub Actions runners, and both must pass before a merge. Linux is also tested in Docker, locally and nightly. macOS is not a target (ADR 0009), so nothing runs on macOS.

- **Linux, with Docker:** `docker/linux-test.Dockerfile` based on the .NET 10 SDK image, adding Xvfb, WebKitGTK, and SteamCMD's 32-bit libraries (`lib32gcc-s1`). `docker compose run tests` runs unit, integration, headless UI and smoke tests on Linux. This works locally on Windows with Docker Desktop. CI runs the same tests in this image in the full suite (`linux-docker.yml`): nightly, on demand, before a release and on pull requests that change it, packaging or platform code (ADR 0015).
- **Linux on pull requests:** `ubuntu-latest`, natively, with the same packages the image adds (ADR 0008). It also runs the format and cleanup checks.
- **Windows:** GitHub Actions `windows-latest`.

## UI testing

UI is tested in four layers, cheapest first. View model and headless tests cover most behaviour.

1. **View model tests** (unit, TUnit): commands, guard dialogs, wizard state, queue logic, update-dialog selection. MVVM makes this the main layer. Dialogs go through an `IDialogService`, so they're asserted, not shown.
2. **Headless Avalonia tests** (`QMM.Tests.UI`, TUnit + `Avalonia.Headless`): real views and bindings rendered without a display. Simulate clicks and keystrokes, and assert on the visual tree. Avalonia's official adapters exist only for xUnit and NUnit, so write a small TUnit helper around `HeadlessUnitTestSession` (start the session once per assembly and dispatch each test onto its UI thread). Add Skia-rendered screenshot comparisons for a few key screens, with golden images per OS and a pixel tolerance. The native web view can't run headless, so these tests use a fake `IWorkshopWebView`.
3. **Workshop script tests** (`QMM.Tests.WebScript`, Playwright for .NET): load `Assets/workshop.js` into real Chromium and WebKit pages built from **trimmed snapshots** of Steam's hub, browse and detail pages (structure only, no third-party descriptions or images, so the repository doesn't redistribute Steam content). Assert on the badges, the hidden Subscribe buttons, the MutationObserver re-run, and the posted messages. A **daily live job** runs the same assertions against the real Steam pages and opens a GitHub issue when Steam's markup changes.
4. **End-to-end with a real window** (`QMM.Tests.E2E`, Appium, which Avalonia's docs recommend for this): five or so critical flows on Windows, nightly, not on every pull request: first-run wizard, add by ID and install into a temp game folder, enable/disable, open the browser and queue a mod from the real Workshop. Linux gets no Appium layer (its desktop automation is poor); instead a small C# AT-SPI2 client drives the same AutomationIds in a real X window (Xvfb): the nightly Linux confirmation flows (Wine prefix, fake Heroic installs, guard, trash, SteamCMD) and the AppImage self-update in the package tests (`docs/decisions/0010-linux-e2e-over-at-spi.md`). Layers 1–3 run on Linux natively on pull requests and in Docker nightly.

Give every interactive control an `AutomationProperties.AutomationId`. Layers 2 and 4 use it to find controls, and it also helps accessibility.

**Tooling is free and open source only** (approved by the maintainer, 2026-11-29). No paid tools (Ranorex, TestComplete, Squish and similar) without their approval.

| Layer | Tool | License |
| --- | --- | --- |
| All | TUnit, NSubstitute | MIT, BSD-3 |
| 2 | Avalonia.Headless (part of Avalonia) | MIT |
| 3 | Microsoft.Playwright for .NET (Chromium + WebKit) | Apache-2.0 |
| 4 | Appium 3 server | Apache-2.0 |
| 4, Windows | `appium-novawindows-driver`; fallback WinAppDriver (free, no longer developed), which Avalonia's docs use | Open source / free |
| 4, Linux | Own AT-SPI2 client on Tmds.DBus.Protocol (ADR 0010) | MIT |
| CI | GitHub Actions on a public repository | Free |

NovaWindows isn't documented for Avalonia, so F23 proved it in a spike: it finds and clicks QMM's menu items by AutomationId on `windows-latest`, including items in a submenu popup (`docs/decisions/0005-windows-e2e-driver.md`). WinAppDriver stays the fallback if a later flow hits a NovaWindows limitation.

## Definition of done (every change)

- [ ] Builds on Windows and Linux with zero warnings.
- [ ] `dotnet format --verify-no-changes --severity info` passes.
- [ ] A cleanup run produces no diff.
- [ ] New code has tests.
- [ ] No unapproved SOLID exception.
- [ ] No new allow-list entry or RS0030 suppression in the guardrail checks without the maintainer's approval.
- [ ] Service lifetimes follow the rule above (transient only without shared state or disposables); one type per file.
- [ ] `docs/spec.md` is updated if behaviour changed.
