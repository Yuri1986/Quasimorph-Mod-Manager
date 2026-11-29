# Heroic fixtures: UNVERIFIED

These files are written from the description in `docs/spec.md` ("Auto-detection") and from memory of Heroic's
format, not recorded from a real Heroic install. F25 checks them on a real Linux machine and replaces them with
trimmed real files if the format differs.

- `installed.json`: Heroic's GOG library (`<heroic config>/gog_store/installed.json`). The game is the entry whose
  `appName` is `1429058266`; its install folder is `install_path`. A second, unrelated game shows that only the
  Quasimorph entry is read.
- `installed-array.json`: the same entry as a bare array, in case the file has no `installed` wrapper.
- `games-config.json`: Heroic's per-game config (`<heroic config>/GamesConfig/1429058266.json`), with `winePrefix`
  under the app name.
- `malformed.json`: a truncated file.

The tokens `{{INSTALL_PATH}}` and `{{WINE_PREFIX}}` are replaced by test folders.
