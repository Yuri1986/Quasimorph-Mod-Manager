# 106 — App shell (F06): report

2026-11-29 · plan: `plans/106-app-shell.md`

## Result

Implemented as planned. Unit and headless UI tests pass on Linux locally; the format check and a cleanup run leave no diff; the build has zero warnings.

## Notes for later features

- **Wiring a menu item:** replace its `UnavailableCommand` property on the menu view model with a real command, and remove `ToolTip.Tip` from the item in `MainWindow.axaml`. `ForUnimplementedItems` counts the stubs (19 now), so lower that number in the same change.
- **Dialogs in view models:** inject `IDialogService`; assert with `RecordingDialogService` (queue answers with `Answer(...)`).
- **Custom dialogs/windows:** derive from `DialogViewModel<TResult>`, register the view with `AddQmmView<TViewModel, TView>()`. Windows for `IWindowService` must be `Window` views.
- **Status-bar notes:** inject `IStatusNotes` and call `Add` from any thread (F18's "Couldn't check for updates: offline").
- **Golden screenshots:** `GoldenScreenshot` in `QMM.Tests.UI/Support/Services`. When a golden for the current OS is missing, the test saves the frame to `TestResults/golden-candidates/` (uploaded by CI as `test-results-<os>`) and skips; on a mismatch it saves the frame and fails. Commit a reviewed candidate to `Shell/Goldens/`.

## Not done / open

- The log pane doesn't auto-scroll to the newest entry (it would need view code-behind; left for a later UI pass).
- An entry logged in the instant between the log pane's snapshot and its subscription is missing from the pane (still in the file).
- `QMM.Tests.WebScript` fails in the cloud container only because the preinstalled Chromium doesn't match Playwright's expected build; unrelated to F06, CI installs its own browser.
