# 132 — Shared E2E scenarios on Windows and Linux

Approved by the maintainer on 2026-12-05 as recommended (proposal doc "QMM E2E scenarios on Windows and Linux: proposal"):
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
2. Offline scenarios: S03, S09 (full), S10, S11 (multi-select), S12 (every offline operation), S13 (rest), S16, S17,
   S18 (full). S15 (offline start) moved to PR 3: Appium can't give QMM its own environment, so QMM has to be started
   by the test and attached through `appTopLevelWindow`. Driver additions: Ctrl+click (`AddRowToSelectionAsync`, W3C
   key actions on Windows, XTest Control on Linux); machine additions: a Launch command for the fake game and
   waiting for it. Settings' segmented and swatch choices got AutomationIds (`Choice.<value>`). Update and the
   download queue under the guard need the network (PR 3).
3. Network scenarios: S04, S07 (test 6 reworded in the spec: the ID folder is adopted and the duplicate check names
   `MCM`; plus the offline Keep this copy), S08 (tests 7, 16, 17), S14 (tests 25–28 against a local fake GitHub
   through the test-only `--github-api`), S15 (offline start: QMM started by the test with `HTTPS_PROXY` on a closed
   port, attached through `appTopLevelWindow` on Windows). Steam scenarios share one SteamCMD per run
   (`SteamCmdCache`, a temp folder) so only the first waits for Valve's CDN. S06 (test 14) followed after PR 4 with collection 3466778759 ("Vanilla QoL Mods"; 3812704297 turned out to be a single mod). Left out: S19's Linux browser
   steps and test 13 (renaming `Assets/workshop.js` in the published app) stay manual, like the other browser
   checks the maintainer runs locally.
4. S20 in package-tests.yml (`Packaging/WhenRefusingTheUpdate`, Order 1 before the update test, which installs the new build): "Later", startup goes on to the mod update check, More → Check for QMM updates offers it again. README: how to run the scenarios on both systems, and the test-only switches.

## Findings

- A second Add click within a second or two in the Workshop browser is dropped silently (known, not fixed here).
- The library stayed empty after the wizard's Finish until Refresh (fixed in PR 1).
- The setup banner stayed after Settings' "Create folder" fixed the mods folder, because no setting changed; it now
  re-checks when the Settings window closes (fixed in PR 2).
- Windows' file dialog opens a `.7z` like a folder (Explorer reads 7-Zip archives), so on Windows QMM's "unpack it
  first" refusal is only reachable by dropping the file; the `.7z` case runs on Linux only.
