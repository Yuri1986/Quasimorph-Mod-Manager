# 124 — E2E flows (F24)

2026-11-29 · requested by the maintainer · brief: `plans/001-features.md`, F24 · driver: ADR 0005 (NovaWindows)

## Goal

Five critical flows against the real published QMM window on `windows-latest`, nightly, each with a temp
`--app-data` and a fake temp game, never a real install.

## Flows

| # | Test | Network | What it proves |
| --- | --- | --- | --- |
| 1 | `Setup/WhenRunningFirstRunWizard/ShouldSaveTheTypedFolders` | no | wizard opens on a fresh app data folder; typed Game, Game data and SteamCMD folders enable Finish and land in `settings.json`; Refresh then lists the fake mod and the setup banner is gone |
| 2 | `Queue/WhenAddingById/ShouldInstallTheMod` | Steam | wizard opens because SteamCMD isn't set up; **Download SteamCMD** bootstraps Valve's SteamCMD; Mods → Add by ID queues 3348894966; **Download queue** installs it into `mods/` and appends it to `Order`; the row appears |
| 3 | `Library/WhenTogglingEnabled/ShouldWriteModPrefs` | no | the row's check box writes `Disabled` in `modprefs.json` and a second click clears it; `Order` unchanged |
| 4 | `WorkshopBrowser/WhenAddingThePageToTheQueue/ShouldQueueTheItem` | Steam | Mods → Open Workshop browser opens WebView2; typing the mod's page in the address bar and pressing Enter enables **Add to queue**, which queues it (`Queue.Entry.<id>`, `queue.json`) |
| 5 | `Library/WhenRemovingAMod/ShouldTrashTheFolder` | no | select a row, press Delete, confirm **Remove**: the folder goes to the trash (or the fallback, whose message is dismissed) and leaves `Order`; the other mod stays |

The F23 spike (`Shell/WhenClickingExitInFileMenu`) stays as a sixth test, now on the shared helpers.

## Decisions

- **Fake game** (`Support/Services/FakeGameInstall`): `Quasimorph.exe` (empty), `Quasimorph_Data/`, `mods/`, a game
  data folder with `modprefs.json`, an app data folder, and a **SteamCMD stub** (empty `steamcmd.exe`). The stub keeps
  the SteamCMD setting valid in the offline flows, so the wizard stays closed; flows 3–5 never run SteamCMD.
  `settings.json` is written directly (schema 1) with both startup update checks off.
- **One session class** (`Support/Services/QmmSession`): starts QMM through Appium, finds by `AutomationId` across
  QMM's windows by polling (implicit wait off), and fails with the element name plus the text of any open QMM dialog,
  which usually says what went wrong. Disposing quits the session and kills leftovers.
- **Only flows 2 and 4 touch Steam**, and they also carry `[Category("Steam")]`. Each flow is its own test, so a Steam
  outage fails those two and leaves the three offline flows green. Both run on the free `windows-latest` runner
  (public repository: no cost).
- **Item 3348894966** (Double Backpack Size): small, and already used by the live SteamCMD and Web API tests.
- **Not in parallel** (`[NotInParallel(E2ETestGroup.Desktop)]`): one desktop, one keyboard.
- **Remove needed a UI entry point.** The spec names a per-mod Remove in the library view, but only "keep one" was
  wired (F14 left it out). Added: the row's context menu **Remove...** (`Library.Mod.Remove`) and Delete on the
  selected row, both calling `IModRemovalWorkflow` and scanning again after a removal. Unit and headless UI tests
  cover it; the spec's Remove section says so.
- **Keyboard over right-click:** flow 5 selects the row by clicking its title (offset from the left edge, clear of
  the check box) and presses Delete, because right-clicking through NovaWindows is unproven.
- **nightly.yml:** timeout 30 → 60 min (SteamCMD bootstrap plus a download), `--minimum-expected-tests 6`.
- **Not tried:** a Mac2 check (macOS dropped, ADR 0009).

## Verification

- Cloud container: whole-solution build with zero warnings; `dotnet format --verify-no-changes --severity info`;
  unit (1087) and headless UI (49) tests.
- GitHub Actions: the nightly `e2e` job via `workflow_dispatch` on this branch; results in `reports/124-e2e-flows.md`.
