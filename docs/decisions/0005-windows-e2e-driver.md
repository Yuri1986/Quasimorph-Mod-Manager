# 0005 — Windows E2E driver: Appium 3 with NovaWindows

- Date: 2026-11-29
- Status: proposed in F23 (`plans/123-e2e-spike.md`); accepted when the maintainer merges it. The macOS (Mac2) follow-up is
  dropped: macOS isn't a target (ADR 0009)
- Amended by: ADR 0011 (CI workflow groups), which moved these jobs into `e2e.yml`, `packages.yml` and the full suite

## Context

CLAUDE.md layer 4 uses Appium for end-to-end tests against a real QMM window. On Windows the candidates were
`appium-novawindows-driver` (open source, maintained, no developer mode, but not documented for Avalonia) and
WinAppDriver (free, used in Avalonia's docs, but no longer developed and needs developer mode). CLAUDE.md asked for a
spike before choosing.

## Spike

`QMM.Tests.E2E/Shell/WhenClickingExitInFileMenu/ShouldExitTheApp` on GitHub Actions `windows-latest` (since the UI
redesign, December 2026, `Shell/WhenClickingExitInMoreMenu`, which clicks `TopBar.More` and `More.Exit` in a flyout
popup instead):

1. Publish QMM self-contained, single-file, `win-x64`.
2. Appium 3 with `appium-novawindows-driver` 1.5.0, Node 22.
3. Open a session with `platformName: Windows`, `automationName: NovaWindows`, `app: QMM.exe`,
   `appArguments: --app-data <temp>`.
4. Find `Menu.File` by accessibility id (UIA `AutomationId`, set through `AutomationProperties.AutomationId`), click
   it; find `Menu.File.Exit`, which lives in the submenu's popup window, click it.
5. Assert the QMM process exits within 30 s.

Result: green on the first run (nightly workflow, `workflow_dispatch`, run 46285104727): 1 test, 1 passed, about
45 s for the test step and about 4.5 minutes for the whole job, most of it installing Appium and publishing.

## Decision

- **Use Appium 3 with `appium-novawindows-driver` for Windows E2E tests.** WinAppDriver isn't needed; CLAUDE.md's
  tool table stays as it is, with WinAppDriver as the fallback.
- The driver version is pinned in `e2e.yml` and `packages.yml` (`@1.5.0`) so a driver release can't break the nightly run silently;
  bump it on purpose.
- The test reads `QMM_E2E_APP`, `QMM_E2E_APPIUM_URL` and `QMM_E2E_AUTOMATION_NAME` from the environment, so switching
  to WinAppDriver later is a workflow change (`QMM_E2E_AUTOMATION_NAME: Windows` with the `appium-windows-driver`),
  not a code change.

## Consequences

- Avalonia's popups (menus) are reachable from the app session without a desktop-root session. F24 (run
  46324500093) showed the same for owned windows: the first-run wizard, message dialogs, the Add by ID dialog and the
  Workshop browser window with WebView2 (driven through its own toolbar, not the page). Text boxes take `SendKeys`,
  W3C key actions (Enter, Delete) reach the focused control, and an offset click selects a list row. Drag-and-drop is
  still untested.
- UI Automation exposes list items, not the `Grid` inside an item template, so a row's `AutomationId` must sit on its
  `ListBoxItem` (set through a `ListBox.Styles` setter) for Appium to find it.
- Tests must stay `[Explicit]`, `[Category("E2E")]` and `[RunOn(OS.Windows)]` until macOS is added.
- **macOS (Mac2 driver) wasn't tried** (optional in the F23 brief). The E2E job now runs on Windows only; the old
  placeholder ran on macOS too. F24 decides whether to add the Mac2 check.
- Not verifiable in the Linux cloud container: the only evidence is the GitHub Actions run.
