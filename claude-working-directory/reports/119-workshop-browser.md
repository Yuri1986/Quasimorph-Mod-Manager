# 119 — Workshop browser window (F19): report

2026-11-29

## What was built

- **Core `WorkshopBrowser/`:** `IWorkshopPageClassifier` (detail / browse / hub / other, ID from `id=` with 6–12
  digits), `IWorkshopNavigationPolicy` (Load / OpenExternally / Block), `IWorkshopPageMessageParser` (the
  `{type, id, title, url}` messages; F20 reuses it for `add` / `remove`), `WorkshopBrowserAddresses`,
  `WorkshopBrowserScripts.UrlWatcher`, and `IWebViewEnginePlatform` (what to install, per OS in QMM.Platform).
- **App `WorkshopBrowser/`:** `IWorkshopWebView` with `NativeWorkshopWebView` over Avalonia's `NativeWebView`
  (profile in `<AppData>/webview/` for WebView2, WebKitGTK and WPE), `IWebViewEngineProbe`
  (`WebViewAdapterInfo.GetAdapterInfo`, no OS checks), `WorkshopBrowserViewModel` (singleton), `IWorkshopBrowserOpener`
  and `WorkshopBrowserWindow` (toolbar, page, docked queue panel).
- Mods → Open Workshop browser is live. The queue panel's double-click and "Open Workshop page" open the item in the
  browser instead of the system browser (`DownloadQueueViewModel` now takes `IWorkshopBrowserOpener` instead of
  `IShellLauncher` and `IDialogService`).
- Toolbar "Add to queue" runs the Add from Workshop guard and `IAddToQueueWorkflow.AddInputsAsync`, so the details
  call, the app check and (since F13b) collection expansion with "Add all / Add missing only" all apply.

## Findings about the web view package (12.1.2)

- **URL-changed event: none for same-document navigation.** The WebView2 adapter subscribes only to
  NavigationStarting/Completed, NewWindowRequested, WebMessageReceived and WebResourceRequested. So QMM uses the script
  path the spec allows: after each completed navigation it runs `UrlWatcher`, which posts `{type:"url", url}` through
  `invokeCSharpAction` (defined by every engine) after `pushState`, `replaceState`, `popstate` and `hashchange`.
- **No download event.** Downloads can't be cancelled directly. The navigation restriction covers it in practice: Steam
  serves nothing downloadable from `steamcommunity.com`, and every other host is cancelled and sent to the system
  browser. Revisit if a later 12.x adds a download event.
- No API to inject a script at document creation, so F20 will also have to run `workshop.js` after each navigation.

## Design notes

- The view models don't depend on each other in a cycle: the queue panel opens the browser through
  `IWorkshopBrowserOpener` → `WorkshopBrowserViewModel`, and the browser window gets the queue panel's view model from
  its view registration (resolved when the window is created).
- The web view lives only while the window is open (`Open()` on Opened, `Close()` on Closed). The engine check runs on
  each open, so an engine installed later works without a restart.

## Tests

- Unit: classifier table, policy table, message parser, the view model with a fake web view (restriction, blocked
  schemes, new windows in the same view, History API messages, back/forward/reload/home/browse all, address bar, Add to
  queue with guard, start page fallback, item requested before/while open, close disposes, missing engine), the opener,
  composition. Menu stub counts updated (Open Workshop browser is no longer a stub).
- UI (headless): toolbar enabled states on an item page, fake page and docked queue shown; missing-engine explanation;
  web view disposed on close.
- Results (Linux, cloud): Unit 1085/1085, UI 47/47, Integration 55/58 (the 3 failures are `[Category("Live")]` tests;
  the cloud proxy blocks Steam). `dotnet format --verify-no-changes --severity info` clean.

## Open: manual check on Windows (maintainer)

The native view can't run headless, and NovaWindows is unproven with WebView (ADR 0005). Please check on Windows:

1. Mods → Open Workshop browser opens the hub; `<AppData>/webview/` gets a WebView2 profile.
2. Open an item from the hub (Steam uses the History API here): the address bar follows and "Add to queue" enables.
3. "Add to queue" on an item adds it to the queue panel on the right; on a collection page the Add all / Add missing
   only choice appears.
4. A link to another site (for example an author's GitHub link) opens in the system browser.
5. Close and reopen the window: an age-gate or language choice made before is remembered.
6. Double-click a queue entry in the main window: the browser opens on that item.
