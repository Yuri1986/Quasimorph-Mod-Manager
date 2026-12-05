# 132 — Shared E2E scenarios on Windows and Linux

Approved by Jerzy on 2026-12-05 as recommended (proposal doc "QMM E2E scenarios on Windows and Linux: proposal"):
20 scenarios written once and run by both drivers, Linux scenarios on one distro (Ubuntu 24.04, the native runner)
plus the four-distro launch smoke, test 6 reworded, a test-only `--github-api` switch. Everything stays on free
standard runners.

## Design

- `IQmmDriver` (Support/Abstractions): find, click, select a row, type, Enter, read, enabled, dialog text, wait,
  answer the open-file dialog, wait for exit. `AppiumQmmDriver` wraps `QmmSession` (UIA Invoke / Value pattern);
  `AtSpiQmmDriver` wraps `AtSpiDesktop` (AT-SPI actions, EditableText, XTest keys after pointing at the target).
- `ITestMachine`: the fake install, the game data folder detection should find, start QMM, start/stop a fake
  `Quasimorph.exe` (renamed `ping.exe` on Windows, mingw exe under Wine on Linux), look into the trash (Recycle Bin
  `$I` files; `~/.local/share/Trash`). `TestMachineFactory` picks the OS's machine.
- Categories: shared scenarios `E2E` (+`Steam`, later `GitHub`); Windows-only `Windows` (WebView2 flows); Linux-only
  `Linux`; packages `Package`. Windows job filter `(E2E)&(!Package)&(!Linux)`, Linux job `(E2E)&(!Package)&(!Windows)`.
- S01 on Windows writes GOG's HKLM key and LocalLow only with `QMM_E2E_MACHINE_SETUP=1` and never over a real install.

## Pull requests, in order

1. Harness, the 17 current flows ported (S01, S02, S05, S09, S11, S12, S18, S19 shared parts), archive import S13
   part 1 (proves the file dialog on both systems; GTK's chooser via the desktop portal on Linux). Found and fixed:
   no library scan after the wizard's Finish (acceptance test 1).
2. Offline scenarios: S03, S09 (full), S10, S11 (multi-select), S12 (all five operations), S13 (rest), S15, S16, S17,
   S18 (full).
3. Network scenarios: S04, S06, S07 (test 6 reworded in the spec), S08, S14 with `--github-api`, S19 Linux steps and
   test 13.
4. S20 in package-tests.yml; README and spec.

## Findings

- A second Add click within a second or two in the Workshop browser is dropped silently (known, not fixed here).
- The library stayed empty after the wizard's Finish until Refresh (fixed in PR 1).
