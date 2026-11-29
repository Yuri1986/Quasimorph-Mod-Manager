# 0002 — Avalonia 12 with its open-source WebView

- Date: 2026-11-29
- Status: accepted; macOS parts superseded by ADR 0009 (macOS dropped)

## Context

The Workshop browser needs an embedded web view on Windows, Linux and macOS. In Avalonia 11 the web view was part
of the paid Avalonia Accelerate offer. Avalonia 12 published `Avalonia.Controls.WebView` (`NativeWebView`) under MIT:
WebView2 on Windows, WKWebView on macOS, WPE WebKit or WebKitGTK on Linux.

## Decision

- Use Avalonia **12.x** for everything, and `Avalonia.Controls.WebView` **12.x** only. Never reference an 11.x package.
- Pinned versions (Directory.Packages.props): Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter
  and Avalonia.Headless **12.2.0**; Avalonia.Controls.WebView **12.1.2** (the newest 12.x release on 2026-11-29; its
  dependency range is Avalonia ≥ 12.0.0).
- QMM.App references the WebView package from the scaffold onwards, so the 12.x pin and the four-RID single-file
  publish are exercised before any browser code exists.
- The browser goes behind `IWorkshopWebView` (spec), so a Linux problem can be fixed by swapping the implementation;
  the community MIT package `NativeWebView` is the known alternative.

## Consequences

- WebView and core Avalonia are one minor version apart (12.1 vs 12.2). Revisit when WebView 12.2.x ships.
- Linux needs WebKitGTK (`libwebkit2gtk-4.1-0`) at runtime; the Docker test image installs it.
