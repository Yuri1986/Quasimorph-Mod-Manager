# 119 — Workshop browser window (F19): plan

2026-11-29

## Scope

Spec "Workshop browser" → Window and navigation, Toolbar "Add to queue", and the Linux part of "Required items and
Linux"; ADR 0002. In-page badges, `Assets/workshop.js` and Required items are F20.

## What the web view package offers (Avalonia.Controls.WebView 12.1.2, read from the assembly)

- `NativeWebView`: `Navigate`, `GoBack`, `GoForward`, `Refresh`, `InvokeScript`, `CanGoBack`, `CanGoForward`,
  `Source`, and the events `NavigationStarted` (cancellable), `NavigationCompleted` (`IsSuccess`),
  `NewWindowRequested` (`Handled`), `WebMessageReceived` (`Body`), `EnvironmentRequested`.
- `EnvironmentRequested` hands one args type per engine: WebView2 (`UserDataFolder`), WebKitGTK
  (`BaseDataDirectory`, `BaseCacheDirectory`), WPE (`DataDirectory`, `CacheDirectory`). The profile goes there.
- `WebViewAdapterInfo.GetAdapterInfo(type)` says per engine whether it is supported and installed, with a reason.
  Linux tries WPE WebKit, then WebKitGTK; Windows WebView2, then WebView1.
- Every engine defines a global `invokeCSharpAction(data)` that posts to `WebMessageReceived`.
- **No URL-changed event for same-document navigation** (the WebView2 adapter doesn't subscribe to `SourceChanged` or
  `HistoryChanged`), so the History API is followed by a tiny script, run after each completed navigation, that
  reports `location.href` after `pushState`, `replaceState`, `popstate` and `hashchange`.
- **No download event.** Downloads can't be cancelled directly; see "Downloads" below.

## Design

Core, `WorkshopBrowser/` (no UI):
- `IWorkshopPageClassifier.Classify(uri)` → `WorkshopPage(Mode, ItemId)`: detail / browse (`appid=2059170`) / hub /
  other, and the ID from the `id=` query parameter (digits, `^\d{6,12}$` like F20's messages).
- `IWorkshopNavigationPolicy.Decide(uri)` → `Load` (http(s) on `steamcommunity.com` or `www.steamcommunity.com`, and
  `about:blank`), `OpenExternally` (other http(s)), `Block` (any other scheme, such as `steam:` or `javascript:`).
- `IWorkshopPageMessageParser.Parse(body)` → `WorkshopPageMessage(Type, Id, Title, Url)` or null. F19 uses `url`;
  F20 adds `add` / `remove` on the same parser.
- `WorkshopBrowserAddresses`: hub, browse-all and item-page URLs; `WorkshopBrowserScripts.UrlWatcher`.
- `IWebViewEnginePlatform.MissingEngineHint`: what to install, one implementation per OS in QMM.Platform.

App, `WorkshopBrowser/`:
- `IWorkshopWebView : IDisposable` (spec): `View` (the control), navigation, script, and the four events with QMM's
  own event args. `NativeWorkshopWebView` wraps `NativeWebView`; `IWorkshopWebViewFactory` creates it with the profile
  in `<AppData>/webview/`. Tests use a fake.
- `IWebViewEngineProbe` (`NativeWebViewEngineProbe` over `GetAdapterInfo`, no OS checks).
- `WorkshopBrowserViewModel` (singleton, disposable): toolbar commands, address bar, page mode, current item, notice,
  engine-missing message. `Open()` / `Close()` are called by the window when it opens and closes; the web view lives
  only while the window is open.
- Toolbar "Add to queue": enabled while the current URL has an ID; runs the Add from Workshop guard, then
  `IAddToQueueWorkflow.AddInputsAsync` (details call and app check; F13b adds collection expansion inside it, so the
  toolbar gets it without a change here).
- `IWorkshopBrowserOpener` (`Show`, `ShowItem(id)`): Mods → Open Workshop browser, and the queue panel's double-click,
  which now opens the item here instead of the system browser.
- `WorkshopBrowserWindow`: toolbar, web view, queue panel docked right (the shared `DownloadQueueViewModel`, set by the
  view registration so the view models don't depend on each other in a cycle).

## Downloads

There is no download event in 12.1.2. Steam's Workshop pages don't serve downloads from `steamcommunity.com`; a link
to any other host is cancelled and opened in the system browser by the navigation policy, so a browser-started
download from another host never runs inside QMM. Recorded in the report as a limit to revisit when the package adds
a download event.

## Tests

- Unit: page classifier table, navigation policy table, message parser, view model with a fake web view (navigation
  restriction, new windows in the same view, History API messages, Add to queue with guard, engine missing, opener).
- UI (headless): the window's toolbar and its enabled states, the docked queue, and the engine-missing message.
- Composition: everything resolves; the view model is shared.
- Manual check on Windows (the native view can't run headless): recorded in the report.
