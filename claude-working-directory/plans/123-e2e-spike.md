# 123 — NovaWindows E2E spike (F23)

2026-11-29 · requested by the maintainer · brief: `plans/001-features.md`, F23

## Goal

Prove which Appium driver can drive QMM's Avalonia window on Windows before F24 writes real flows.

## Decisions

- **One explicit test** in `QMM.Tests.E2E`: `Shell/WhenClickingExitInFileMenu/ShouldExitTheApp.FoundByAutomationId`,
  `[Explicit]`, `[Category("E2E")]`, `[RunOn(OS.Windows)]`. It opens a session for the published `QMM.exe` with a temp
  `--app-data`, clicks `Menu.File` and then `Menu.File.Exit` by `AutomationId` (Appium's accessibility-id locator,
  which maps to UIA `AutomationId`), and asserts the QMM process exits within 30 s. It replaces the placeholder.
- **Client:** `Appium.WebDriver` (Apache-2.0, brings `Selenium.WebDriver`, Apache-2.0), centrally versioned.
- **Configuration through environment variables**, read by `Support/Services/E2ESettingsReader` (instance, no
  statics): `QMM_E2E_APP` (required), `QMM_E2E_APPIUM_URL`, `QMM_E2E_AUTOMATION_NAME` (default `NovaWindows`). The
  WinAppDriver fallback, if needed, is then a workflow change, not a code change.
- **nightly.yml `e2e` job:** `windows-latest` only; installs Node 22, Appium 3 and `appium-novawindows-driver`,
  publishes QMM self-contained single-file for `win-x64`, starts Appium in the background, runs the E2E project with
  `--minimum-expected-tests 1` (so a test that silently isn't selected fails), uploads `appium.log`.
- **`workflow_dispatch` input `job`** (`all`, `live`, `e2e`, `steam-markup-check`), so one job can be run on a branch
  without the others.
- **macOS (Mac2) is left out** of this spike (optional in the brief); F24 decides. The old placeholder ran on macOS
  too; the job now runs on Windows only.
- **Fallback:** if NovaWindows can't find or click the menu items, rerun with WinAppDriver (needs developer mode on
  the runner) and record why in the ADR.

## Verification

Only on GitHub's Windows runner (the cloud container is Linux). The test is triggered with
`workflow_dispatch` (`job: e2e`) on this branch. Locally: build and format checks for the whole solution.

## Out of scope

The real flows (F24) and the Mac2 check.
