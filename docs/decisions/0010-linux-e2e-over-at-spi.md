# 0010 — Linux end-to-end flows over AT-SPI2

- Date: 2026-12-05
- Status: accepted by the maintainer (plan 130, "QMM: installation package and Linux confirmation tests", approved 2026-12-05)
- Amends: CLAUDE.md "UI testing" layer 4, which had no Linux layer
- Amended by: ADR 0011 (CI workflow groups), which moved these jobs into `e2e.yml`, `packages.yml` and the full suite

## Context

Appium has no maintained Linux desktop driver. KDE's AT-SPI WebDriver needs the KWin compositor built from source,
and dogtail would add Python to a C# test suite. Avalonia 12 publishes its controls on AT-SPI2, the Linux
accessibility bus. Without a real-window layer on Linux, nothing proved Heroic detection against a real Wine prefix,
the guard against a real Wine process, the real trash, or the AppImage's self-update button.

A spike on 2026-12-05 (Ubuntu 24.04, Xvfb, `dbus-run-session`, `at-spi-bus-launcher`, at-spi2-core 2.52) showed that
every `AutomationProperties.AutomationId` arrives as the AT-SPI `AccessibleId`, buttons and menu items have a `click`
action, list items a `select` action, text boxes implement EditableText, and popup menus and the wizard window are
found.

## Decision

- A small C# AT-SPI2 client in `QMM.Tests.E2E` (`Support/Services/AtSpiConnector.cs`, `AtSpiDesktop.cs`) over
  Tmds.DBus.Protocol (MIT; the version Avalonia 12 itself uses). It finds elements by AutomationId, clicks, selects,
  types, reads text and enabled state, and can limit a search to one process.
- The Windows flows' locators are reused. Linux flows carry `[RunOn(OS.Linux)]` and Category `LinuxConfirmation`
  (`linux-confirmation.yml`, nightly and on Linux platform pull requests) or `Package` (`package-tests.yml`).
- The job runs QMM under Xvfb in a `dbus-run-session` with `at-spi-bus-launcher --launch-immediately`.

## Consequences

- Linux gets a real-window layer: Heroic detection for package, Flathub and Proton-style installs against a
  `wineboot` prefix, enable/disable writing `modprefs.json` in the prefix, the guard against a fake game under Wine,
  the freedesktop trash, the Workshop browser window with WebKitGTK, Linux SteamCMD, and the AppImage self-update.
- Not covered: what a real Heroic writes after installing the real game (GOG account), WebKitGTK page content,
  Wayland and HiDPI. Acceptance test 15 keeps a manual part for those.
- Keys and pointer gestures (drag and drop, Delete) aren't driven; flows use buttons instead.

## Update (2026-12-05, plan 132)

The Linux flows and the Windows E2E flows became one set of shared scenarios over `IQmmDriver` (Appium/NovaWindows
on Windows, this AT-SPI client on Linux) and `ITestMachine` (fake install, fake game, trash per system). Keys are
now sent through AT-SPI's XTest bridge where a scenario needs them (Enter in the browser's address bar, Ctrl+L in GTK's
file chooser), after pointing at the target, since Xvfb without a window manager sends keys to the window under the
pointer.
