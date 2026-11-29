#!/usr/bin/env bash
# Tests scripts/collect-heroic-info.sh against a generated home folder. Run: scripts/tests/collect-heroic-info.test.sh
set -euo pipefail

script="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/collect-heroic-info.sh"
root="$(mktemp -d)"
trap 'rm -rf "$root"' EXIT
home="$root/home"
me="$(id -un)"
failures=0

if command -v sha256sum > /dev/null; then sha=(sha256sum); else sha=(shasum -a 256); fi

# A native Heroic config with Quasimorph installed under Wine, plus another game that must not be reported.
heroic="$home/.config/heroic"
prefix="$home/Games/Heroic/Prefixes/default/Quasimorph"
mkdir -p "$heroic/gog_store" "$heroic/GamesConfig" "$home/Games/Heroic/Quasimorph" \
  "$prefix/drive_c/users/$me/AppData/LocalLow/Magnum Scriptum LTD/Quasimorph" "$prefix/drive_c/users/Public"
touch "$home/Games/Heroic/Quasimorph/Quasimorph.exe" "$home/Games/Heroic/Quasimorph/goggame-1429058266.info" \
  "$prefix/drive_c/users/$me/AppData/LocalLow/Magnum Scriptum LTD/Quasimorph/Player.log"
cat > "$heroic/gog_store/installed.json" << JSON
{"installed": [
  {"platform": "windows", "install_path": "$home/Games/Heroic/SecretOtherGame", "appName": "1207658924"},
  {"platform": "windows", "executable": "", "install_path": "$home/Games/Heroic/Quasimorph", "appName": "1429058266",
   "version": "0.9", "is_dlc": false, "language": "en-US"}
]}
JSON
cat > "$heroic/GamesConfig/1429058266.json" << JSON
{"1429058266": {"winePrefix": "$prefix", "wineVersion": {"bin": "$home/.config/heroic/tools/wine/bin/wine", "name": "Wine-GE", "type": "wine"}, "language": "en"},
 "version": "v0", "explicit": true}
JSON
echo '{"defaultSettings": {"defaultInstallPath": "~/Games/Heroic", "winePrefix": "~/Games/Heroic/Prefixes/default", "secretToken": "abc"}}' \
  > "$heroic/config.json"

before="$(cd "$root" && find . -print0 | sort -z | xargs -0 ls -ld --time-style=+%s | "${sha[@]}"; \
  find . -type f -print0 | sort -z | xargs -0 "${sha[@]}" | "${sha[@]}")"
output="$(XDG_CONFIG_HOME= "$script" --home "$home" 2>&1)"
after="$(cd "$root" && find . -print0 | sort -z | xargs -0 ls -ld --time-style=+%s | "${sha[@]}"; \
  find . -type f -print0 | sort -z | xargs -0 "${sha[@]}" | "${sha[@]}")"

check() {
  local name="$1" result="$2"
  if [ "$result" = "0" ]; then echo "ok   $name"; else echo "FAIL $name"; failures=$((failures + 1)); fi
}
has() { grep -qF -- "$1" <<< "$output"; echo $?; }
lacks() { if grep -qF -- "$1" <<< "$output"; then echo 1; else echo 0; fi; }

check "changes nothing" "$([ "$before" = "$after" ]; echo $?)"
check "finds the native config folder" "$(has 'native (~/.config): ~/.config/heroic -> exists')"
check "reports the Flatpak folder as missing" "$(has 'Flatpak: ~/.var/app/com.heroicgameslauncher.hgl/config/heroic -> missing')"
check "reads the install path" "$(has 'install_path = "~/Games/Heroic/Quasimorph"')"
check "lists the game files" "$(has "game files: ['Quasimorph.exe', 'goggame-1429058266.info']")"
check "reads the Wine prefix" "$(has 'winePrefix under "1429058266" = "~/Games/Heroic/Prefixes/default/Quasimorph"')"
check "reads the Wine version" "$(has '"type": "wine"')"
check "finds the game data folder" "$(has 'Magnum Scriptum LTD/Quasimorph exists')"
check "anonymizes the user name" "$(has '<user>: AppData/LocalLow exists')"
check "never prints the home folder" "$(lacks "$home")"
check "skips other games" "$(lacks 'SecretOtherGame')"
check "skips unrelated settings" "$(lacks 'secretToken')"
check "ends cleanly" "$(has '== end ==')"

if [ "$failures" -gt 0 ]; then
  echo "--- output ---"
  echo "$output"
  echo "$failures check(s) failed"
  exit 1
fi
echo "all checks passed"
