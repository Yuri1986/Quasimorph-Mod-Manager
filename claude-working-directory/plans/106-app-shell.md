# 106 — App shell (F06)

2026-11-29 · requested by the maintainer · brief: `001-features.md`, F06

## Approach

- **Menu:** the spec's full menu (already laid out in `MainWindow.axaml` by the scaffold) gets a command per item. Commands live on four small menu view models (`FileMenuViewModel`, `ModsMenuViewModel`, `GameMenuViewModel`, `HelpMenuViewModel`) exposed by `MainWindowViewModel`, so parallel features edit different files instead of one growing class. Each unbuilt item is bound to an `UnavailableCommand("Fnn")` (never executable, so the item shows disabled) with a "Coming in Fnn" tooltip (`ToolTip.ShowOnDisabled`). A later feature replaces one property with a real command and drops the tooltip.
- **Dialogs (`Dialogs/`):** `IDialogService` (message, error with buttons, confirm, custom `DialogViewModel<TResult>`), `IWindowService` (non-modal secondary windows, activates an open one), `IFilePickerService` over `IStorageProvider`. Views are found through `IViewFactory`, fed by `ViewRegistration`s added with `services.AddQmmView<TViewModel, TView>()`. Message, error and confirm share one `MessageDialogViewModel`/`MessageDialogView` (first button default, last button cancel).
- **Threading:** `IUiDispatcher` wraps Avalonia's dispatcher so view models updated from background threads stay testable.
- **Status bar:** `IStatusNotes` (singleton, UI-thread collection) plus `IStartupStatusNotes`, which posts F02's unusable-settings problem and F03's log-folder fallback at startup.
- **Setup banner:** `SetupBannerViewModel` (singleton) with `Update(invalidSettings)`, text "Setup incomplete: <list>." and a stub "Open settings" button; F07 drives it.
- **Log pane:** `LogPaneViewModel` (singleton, disposable feed subscription) shows `ILogFeed`'s snapshot then live entries, capped at `LogFeed.Capacity`.
- **Main content:** placeholder panel (`MainContent`) for F13/F14.

## Tests

- Unit: menu stubs, Exit, banner, log pane (snapshot, live, capacity, dispose, levels), status notes, startup notes, message dialog buttons and result, view factory, container resolution.
- UI (headless): full menu tree in spec order with commands, disabled stubs with matching tooltips; log entry from another thread appears; banner; status note; confirm dialog returns the clicked button; golden screenshot of the empty main window per OS.
- Fakes in Tests.Common: `RecordingDialogService`, `ImmediateUiDispatcher`, `RecordingLifetime`, `MainWindowViewModelBuilder`.
