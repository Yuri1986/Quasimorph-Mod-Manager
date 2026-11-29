# Heroic fixtures: checked against source, not yet against a real install

These files were written from the description in `docs/spec.md` ("Auto-detection"). F25 (2026-11-29) checked their
layout against the code of ludusavi 0.31.0 (`src/scan/launchers/heroic.rs` and `heroic/gog.rs`), a save-backup tool
that reads real Heroic installs. They match it. Nobody has recorded them from a real Heroic install yet; whoever runs
`scripts/collect-heroic-info.sh` on one should replace them with trimmed real files if the format differs.

- `installed.json`: Heroic's GOG library (`<heroic config>/gog_store/installed.json`), an object with an `installed`
  array. The game is the entry whose `appName` is `1429058266`; its install folder is `install_path`. A second,
  unrelated game shows that only the Quasimorph entry is read.
- `installed-array.json`: the same entry as a bare array. Ludusavi doesn't accept this shape; QMM does, to be lenient.
- `games-config.json`: Heroic's per-game config (`<heroic config>/GamesConfig/1429058266.json`), with `winePrefix`
  and `wineVersion` (`type` is `wine` or `proton`) under the app name.
- `malformed.json`: a truncated file.

The tokens `{{INSTALL_PATH}}` and `{{WINE_PREFIX}}` are replaced by test folders.
