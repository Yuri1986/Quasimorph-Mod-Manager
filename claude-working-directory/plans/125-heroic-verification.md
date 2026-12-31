# 125 — Heroic verification on real Linux (F25)

Goal: replace the spec's from-memory Heroic paths and keys (spec "Auto-detection") with ones checked on a real
Linux machine with Heroic, and fix F04's detectors and fixtures to match.

## Step 1: collect (this PR)

- `scripts/collect-heroic-info.sh`, read-only. It reports:
  - which Heroic config folders exist: native `$XDG_CONFIG_HOME/heroic` and `~/.config/heroic`, Flatpak
    `~/.var/app/com.heroicgameslauncher.hgl/config/heroic`, and Snap (to rule it out);
  - file names in each folder's top level and `gog_store/`, whether `GamesConfig/1429058266.json` exists, and which
    files mention the GOG id (relative paths only);
  - the shape of `gog_store/installed.json` and, for the Quasimorph entry only, its key names and types plus the values
    of `appName`, `platform`, `install_path`, `executable`, `version`, `is_dlc`;
  - the per-game config's key names and types plus `winePrefix` (under the app id or at the root) and `wineVersion`;
  - `config.json` `defaultSettings` install path and Wine prefix (the fallback when a game has no own prefix);
  - the install folder's game files (Quasimorph*, goggame*, *.exe, *.x86_64, *.sh);
  - every Wine prefix found (from config, and any `drive_c` under `~/Games/Heroic/Prefixes`, with Proton's `pfx/`),
    its `drive_c/users/*` accounts, whether `AppData/LocalLow/Magnum Scriptum LTD/Quasimorph` exists, and its entries;
  - whether the native-Linux Unity data folder `~/.config/unity3d/Magnum Scriptum LTD/Quasimorph` exists.
- Privacy: the home folder prints as `~`, the user name as `<user>`; no other games, no account data, no other keys.
- `scripts/tests/collect-heroic-info.test.sh` builds a fake home, runs the script with `--home`, and checks the
  output, that nothing on disk changed, and that the home folder, other games and unrelated settings never appear.
  It runs in CI (Linux Docker job, before the image build).
- Plan index: fix F04's status typo (`☐☑` → `☑`).

## Step 2: fix (after the maintainer's output)

- Update `HeroicGogLibrary`, `LinuxGameLocator`, `LinuxGameDataLocator` and their fixtures to the real file names,
  keys and prefix layout; add tests for any case the real data shows (for example the default-prefix fallback).
- Update the spec's "Auto-detection" bullets and mark them verified with the date; remove the "from memory" warning.
- Write `reports/125-heroic-verification.md`, tick F25 in the index.

## Change of plan (2026-11-29)

The maintainer has no Linux machine with Heroic. Step 2 instead checks F04 against ludusavi 0.31.0's Heroic reader, which
parses real Heroic installs, and leaves the real-machine run (spec test 15) open for whenever a machine is available
(for example Heroic under WSL2 on Windows).
