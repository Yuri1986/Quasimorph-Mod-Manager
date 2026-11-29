# 125 — Heroic verification (F25): report

## Outcome

F04's Heroic detection matches the code of ludusavi 0.31.0 (`src/scan/launchers/heroic.rs`, `heroic/gog.rs`), a
widely used save-backup tool that reads real Heroic installs. No detector logic changed. A real-machine check is
still open, because no Linux machine with Heroic was available.

## What ludusavi confirms

| Spec / F04 | Ludusavi | Result |
| --- | --- | --- |
| `<heroic>/gog_store/installed.json` | `gog_store/installed.json` | match |
| object with `installed` array (bare array also accepted) | `struct Data { installed: Vec<Game> }` | match; bare array is QMM leniency |
| entry keys `appName`, `install_path` | `appName`, `install_path`, `platform` | match |
| `<heroic>/GamesConfig/1429058266.json`, `winePrefix` under the app id (root also accepted) | map keyed by app name, `winePrefix`, `wineVersion.type` | match; root is QMM leniency |
| Proton prefix in `<winePrefix>/pfx/`, searched as well as the prefix itself | returns `winePrefix` unchanged; comment: usually `pfx/`, but one Flatpak case had none | match (QMM searches both) |
| Flatpak root `~/.var/app/com.heroicgameslauncher.hgl/config/heroic` | `FLATPAK_SUFFIX` constant, same string | match |

Ludusavi's default native root wasn't found in the files read; `$XDG_CONFIG_HOME/heroic` (default
`~/.config/heroic`) follows from Heroic being an Electron app whose app-data folder on Linux is `$XDG_CONFIG_HOME`.

## Changes

- `scripts/collect-heroic-info.sh` (read-only) and `scripts/tests/collect-heroic-info.test.sh` (CI, Linux job).
- Spec "Auto-detection": says the layout was checked against source on 2026-11-29, describes the `installed` wrapper
  as the real shape and `pfx/` as usual but not guaranteed. The "from memory" warning is gone.
- `HeroicGogLibrary` remarks, fixture README and test comments now say "checked against source".
- `release.yml` dry-run path filter narrowed to its own script test.
- Plan index: F04 typo fixed, F25 ticked with "real-machine run open".

## Open

- Spec test 15 on a real machine: run `scripts/collect-heroic-info.sh` and compare. Heroic in WSL2 on Windows would do.
