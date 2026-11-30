# 124 — E2E flows (F24): report

2026-11-29 · plan: `plans/124-e2e-flows.md` · driver: ADR 0005

## Result

All five flows plus the F23 spike pass on `windows-latest` (nightly workflow, `workflow_dispatch` with `job: e2e`,
run 46324500093): total 6, succeeded 6, skipped 0. The test step took 1 min 29 s, the whole job about 5 minutes
(installing Appium and publishing dominate). The two Steam flows were fast: SteamCMD bootstrap plus the download of
3348894966 finished inside that time.

## What changed

- `QMM.Tests.E2E`: five flows (wizard, add by ID + install, enable/disable, Workshop browser queue, remove), shared
  `Support/Services/QmmSession`, `FakeGameInstall`, `E2ESettingsReader` (now takes `ISystemEnvironment`), and the
  F23 test moved onto them. All `[NotInParallel(E2ETestGroup.Desktop)]`; the Steam flows also carry
  `[Category("Steam")]`.
- **Library Remove** (spec gap): the row's context menu **Remove...** (`Library.Mod.Remove`) and Delete on the
  selected row, through `IModRemovalWorkflow`, then a rescan. Unit tests (`WhenRemovingFromTheList`) and headless UI
  tests (Delete key, context menu).
- **AutomationIds on list items:** `Library.Mod.<folder>` and `Queue.Entry.<id>` moved from the item template's
  `Grid` to the `ListBoxItem`. Headless tests that looked for the `Grid` now look for the `ListBoxItem`.
- `nightly.yml`: E2E timeout 60 min, `--minimum-expected-tests 6`.
- Spec "Remove"; ADR 0005 consequences (owned windows, WebView2 window, list items).

## Iterations on GitHub Actions

1. Run 46323452317: 2 of 6 passed (Exit, enable/disable). The other four timed out looking for
   `Library.Mod.<folder>` or `Queue.Entry.<id>`: Avalonia doesn't expose a `Grid` to UI Automation, so those IDs were
   invisible to Appium even though the check box inside the same row was found. SteamCMD bootstrap and Add by ID had
   already worked in that run.
2. Run 46324500093 after moving the IDs to the list items: 6 of 6.

## Verified where

- Cloud container (Linux): build with zero warnings, `dotnet format --verify-no-changes --severity info`, unit
  1087/1087, headless UI 49/49.
- GitHub Actions: PR CI (ubuntu-latest, windows-latest) and the E2E job above.

## Notes

- A Steam outage fails only `Queue/WhenAddingById` and `WorkshopBrowser/WhenAddingThePageToTheQueue`; the job still
  goes red, which is intended (nightly signal), but the offline flows report separately.
- The Workshop browser flow drives the toolbar (address bar, Add to queue), not the page inside WebView2; the
  injected page buttons stay covered by the Playwright layer (`QMM.Tests.WebScript`).
- One run is the only evidence so far; watch the first few scheduled nightly runs for flakiness.
