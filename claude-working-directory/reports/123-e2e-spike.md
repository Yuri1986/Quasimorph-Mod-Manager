# 123 — NovaWindows E2E spike (F23): report

2026-11-29 · plan: `plans/123-e2e-spike.md` · ADR: `docs/decisions/0005-windows-e2e-driver.md`

## Result

NovaWindows works with Avalonia. On `windows-latest`, Appium 3 + `appium-novawindows-driver` 1.5.0 started the
published QMM, clicked File and then File → Exit by `AutomationId`, and QMM exited. First run green
(nightly run 46285104727, `workflow_dispatch` with `job: e2e`): total 1, succeeded 1, skipped 0. WinAppDriver wasn't
needed.

## What changed

- `QMM.Tests.E2E`: placeholder removed; `Shell/WhenClickingExitInFileMenu/ShouldExitTheApp.FoundByAutomationId`
  added (explicit, `E2E`, Windows only), with `Support/Models/E2ESettings`.
- `Directory.Packages.props`: `Appium.WebDriver` 9.0.0 (Apache-2.0).
- `nightly.yml`: real E2E job (Windows only), `workflow_dispatch` input `job` to run one job alone, Appium log
  uploaded as an artifact.
- CLAUDE.md "UI testing": the spike sentence now points to ADR 0005.

## Verified where

- Cloud container (Linux): whole-solution build with zero warnings, `dotnet format --verify-no-changes --severity info`.
- GitHub Actions: PR CI on Windows, macOS, Linux (Docker); the E2E job on `windows-latest`.
- Not verified: macOS Mac2 (not attempted), anything beyond menus (dialogs, WebView2).

## Notes

- CA1822 (enforced at `info`) turns helper methods that don't use instance state into `static`, so the settings
  reader lives as a private static method in the test class, like `FindRepositoryRoot` in the smoke tests, rather
  than as a separate class with a static method.
- `--minimum-expected-tests 1` makes the E2E step fail if the filter ever selects nothing.
