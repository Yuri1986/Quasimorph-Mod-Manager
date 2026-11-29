# 104 — Game and game-data folder detection (F04): report

2026-11-29 · plan: `plans/104-game-detection.md`

## Result

- `IGameLocator` / `IGameDataLocator` (Core) with Windows, Linux and macOS implementations (Platform), registered
  per OS by `AddQmmGameDetection()`.
- Spec acceptance test 1 (detection part): covered on Windows fakes (`WhenLocatingGameOnWindows/ForGogRegistry`,
  `WhenLocatingGameDataOnWindows/ForLocalLow`).
- Spec acceptance test 15 (detection part): covered on Linux fixtures (`WhenLocatingGameOnLinux/ForHeroicLibrary`,
  `WhenLocatingGameDataOnLinux/ForHeroicWinePrefix`).
- Malformed Heroic JSON yields no candidates and exactly one warning (`ForMalformedHeroicLibrary`, `ForHeroicWinePrefix`).
- Local run (Linux): build with zero warnings, `dotnet format --verify-no-changes --severity info` clean, unit 82/82,
  integration 7 passed + 3 Windows-only skipped. Windows and macOS: see the PR's CI.

## Spec changes

"Auto-detection": candidates must exist, are ordered and deduplicated, and failures are warnings; `Program Files (x86)`
is searched on every fixed drive; `XDG_CONFIG_HOME` is honoured for Heroic and Unity; Heroic key names
(`appName`, `install_path`) and the two accepted shapes are written down; Proton's `pfx/` is searched.

## Unverified (needs a real machine)

- **Heroic (F25):** file locations, `installed.json` shape and keys, `GamesConfig/1429058266.json` and `winePrefix`,
  Proton's `pfx/` layout. The fixtures are written from the spec, not recorded.
- **Wine folder names:** the search expects `AppData/LocalLow` with that exact case (what current Wine creates).
  Very old prefixes with `Application Data` aren't searched.
- **macOS:** whether a native build exists at all, and if so whether Unity uses
  `~/Library/Application Support/Magnum Scriptum LTD/Quasimorph` or a bundle-ID folder. What the game folder should be
  for a `.app` bundle (where `mods/` would live) is also open; the locator returns the bundle folder.
