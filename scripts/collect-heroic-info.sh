#!/usr/bin/env bash
# Collects what QMM's Linux game detection needs to know about a Heroic Games Launcher install of Quasimorph (GOG),
# so the detectors and docs/spec.md can be checked against a real machine (feature F25).
#
# Read-only: it only reads files and lists folders. It writes, moves and deletes nothing, starts no launcher and
# needs no root. It prints file and key names, and the values of only the keys that detection uses (app name,
# platform, install path, executable, Wine prefix, Wine version). The home folder is printed as "~" and the user
# name as "<user>". No other file contents, no list of other installed games, no account data.
#
# Run: bash scripts/collect-heroic-info.sh            (needs python3, which every mainstream distro ships)
# Then paste the whole output back. Options: --home <folder> reads another home folder (used by the tests).
set -euo pipefail

home="${HOME:-}"
if [ "${1:-}" = "--home" ]; then
  home="${2:?--home needs a folder}"
fi

if ! command -v python3 > /dev/null; then
  echo "python3 was not found. Install it (for example 'sudo apt install python3') and run this script again." >&2
  exit 1
fi

QMM_HOME="$home" QMM_USER="$(id -un 2> /dev/null || echo "${USER:-}")" python3 -I - << 'PY'
import json
import os
import re
import subprocess

APP_ID = "1429058266"
GAME_DATA = os.path.join("Magnum Scriptum LTD", "Quasimorph")
FLATPAK_ID = "com.heroicgameslauncher.hgl"
MAX_SCAN_BYTES = 5 * 1024 * 1024

home = os.path.realpath(os.environ["QMM_HOME"]) if os.environ.get("QMM_HOME") else ""
user = os.environ.get("QMM_USER", "")


def anon(value):
    """Prints a path or value with the home folder as ~ and the user name (as a path segment) as <user>."""
    if not isinstance(value, str):
        return value
    text = value
    if home:
        text = re.sub(re.escape(home) + r"(?=/|\\|\b|$)", "~", text)
    if user:
        text = re.sub(r"(?<![^/\\])" + re.escape(user) + r"(?![^/\\])", "<user>", text)
    return text


def say(text=""):
    print(anon(text) if isinstance(text, str) else text)


def kind(value):
    return {dict: "object", list: "array", str: "string", bool: "bool", int: "number", float: "number"}.get(
        type(value), "null")


def load_json(path):
    try:
        with open(path, encoding="utf-8") as handle:
            return json.load(handle), None
    except Exception as error:  # Any failure is reported, never fatal.
        return None, type(error).__name__


def names(folder):
    try:
        return sorted(os.listdir(folder))
    except OSError:
        return None


def expand(path):
    if not isinstance(path, str) or not path:
        return None
    if path == "~" or path.startswith("~/"):
        path = home + path[1:]
    return os.path.normpath(path)


# --- Environment ---------------------------------------------------------------------------------------------------
say("== QMM Heroic info (F25) ==")
os_release = {}
try:
    with open("/etc/os-release", encoding="utf-8") as handle:
        for line in handle:
            key, _, value = line.strip().partition("=")
            os_release[key] = value.strip('"')
except OSError:
    pass
say(f"distro: {os_release.get('ID', '?')} {os_release.get('VERSION_ID', '')}".rstrip())
xdg = os.environ.get("XDG_CONFIG_HOME")
say(f"XDG_CONFIG_HOME: {xdg if xdg else '(not set)'}")
say(f"heroic on PATH: {'yes' if any(os.access(os.path.join(p, 'heroic'), os.X_OK) for p in os.environ.get('PATH', '').split(':') if p) else 'no'}")
try:
    info = subprocess.run(["flatpak", "info", FLATPAK_ID], capture_output=True, text=True, timeout=20)
    version = next((l.split(":", 1)[1].strip() for l in info.stdout.splitlines() if l.strip().startswith("Version:")), None)
    say(f"Heroic Flatpak: {'installed, version ' + version if info.returncode == 0 else 'not installed'}")
except (OSError, subprocess.SubprocessError):
    say("Heroic Flatpak: flatpak not available")

# --- Heroic config folders -----------------------------------------------------------------------------------------
roots = []
for label, path in [
    ("native ($XDG_CONFIG_HOME)", os.path.join(xdg, "heroic") if xdg else None),
    ("native (~/.config)", os.path.join(home, ".config", "heroic")),
    ("Flatpak", os.path.join(home, ".var", "app", FLATPAK_ID, "config", "heroic")),
    ("Snap", os.path.join(home, "snap", "heroic", "current", ".config", "heroic")),
]:
    if path and all(os.path.realpath(path) != os.path.realpath(r) for _, r in roots):
        roots.append((label, path))

say()
say("== Heroic config folders ==")
found_roots = []
for label, root in roots:
    exists = os.path.isdir(root)
    say(f"{label}: {root} -> {'exists' if exists else 'missing'}")
    if exists:
        found_roots.append((label, root))

prefixes = []  # (source, path)
install_paths = []

for label, root in found_roots:
    say()
    say(f"== {label}: {root} ==")
    say(f"top-level entries: {names(root)}")
    say(f"gog_store entries: {names(os.path.join(root, 'gog_store'))}")
    games_config = names(os.path.join(root, "GamesConfig"))
    say(f"GamesConfig: {'missing' if games_config is None else str(len(games_config)) + ' files'}"
        f", {APP_ID}.json {'exists' if games_config and APP_ID + '.json' in games_config else 'missing'}")

    hits = []
    for folder, dirs, files in os.walk(root):
        dirs[:] = [d for d in dirs if d not in ("Cache", "Code Cache", "GPUCache", "Service Worker", "blob_storage")]
        for name in files:
            path = os.path.join(folder, name)
            try:
                if os.path.getsize(path) > MAX_SCAN_BYTES:
                    continue
                with open(path, "rb") as handle:
                    if APP_ID.encode() in handle.read():
                        hits.append(os.path.relpath(path, root))
            except OSError:
                continue
    say(f"files that mention {APP_ID}: {sorted(hits)}")

    # installed.json
    installed_file = os.path.join(root, "gog_store", "installed.json")
    data, error = load_json(installed_file)
    say()
    say("-- gog_store/installed.json --")
    if data is None:
        say(f"not read: {error}")
    else:
        if isinstance(data, dict):
            say(f"shape: object with keys {sorted(data.keys())}")
            entries = data.get("installed")
        else:
            say(f"shape: {kind(data)}")
            entries = data
        entries = entries if isinstance(entries, list) else []
        say(f"entries: {len(entries)}")
        matches = [e for e in entries if isinstance(e, dict) and APP_ID in (str(v) for v in e.values())]
        say(f"entries that mention {APP_ID}: {len(matches)}")
        for entry in matches:
            say("keys: " + ", ".join(f"{k} ({kind(v)})" for k, v in entry.items()))
            for key in ("appName", "platform", "install_path", "executable", "version", "is_dlc"):
                if key in entry:
                    say(f"  {key} = {json.dumps(anon(entry[key]))}")
            path = expand(entry.get("install_path"))
            if path:
                install_paths.append(path)

    # Per-game config
    config_file = os.path.join(root, "GamesConfig", APP_ID + ".json")
    data, error = load_json(config_file)
    say()
    say(f"-- GamesConfig/{APP_ID}.json --")
    if data is None:
        say(f"not read: {error}")
    elif not isinstance(data, dict):
        say(f"shape: {kind(data)}")
    else:
        say("top-level keys: " + ", ".join(f"{k} ({kind(v)})" for k, v in data.items()))
        for where, settings in [(f'under "{APP_ID}"', data.get(APP_ID)), ("at the root", data)]:
            if not isinstance(settings, dict):
                continue
            if settings is not data:
                say(f"keys {where}: " + ", ".join(f"{k} ({kind(v)})" for k, v in settings.items()))
            if "winePrefix" in settings:
                say(f"  winePrefix {where} = {json.dumps(anon(settings['winePrefix']))}")
                if expand(settings["winePrefix"]):
                    prefixes.append((f"{label} GamesConfig {where}", expand(settings["winePrefix"])))
            wine = settings.get("wineVersion")
            if isinstance(wine, dict):
                say("  wineVersion = " + json.dumps({k: anon(wine.get(k)) for k in ("type", "name", "bin") if k in wine}))

    # Global config (defaults used when a game has no own setting)
    data, error = load_json(os.path.join(root, "config.json"))
    say()
    say("-- config.json (defaults only) --")
    if data is None:
        say(f"not read: {error}")
    else:
        defaults = data.get("defaultSettings") if isinstance(data, dict) else None
        if isinstance(defaults, dict):
            for key in ("defaultInstallPath", "winePrefix", "defaultWinePrefix"):
                if key in defaults:
                    say(f"  defaultSettings.{key} = {json.dumps(anon(defaults[key]))}")
                    if key != "defaultInstallPath" and expand(defaults[key]):
                        prefixes.append((f"{label} config.json {key} (+ /Quasimorph)",
                                         os.path.join(expand(defaults[key]), "Quasimorph")))
        else:
            say("no defaultSettings object; top-level keys: " + str(sorted(data.keys()) if isinstance(data, dict) else kind(data)))

# --- Install folders -----------------------------------------------------------------------------------------------
say()
say("== Install folders ==")
shown = set()
for path in install_paths + [os.path.join(home, "Games", "Heroic", "Quasimorph"), os.path.join(home, "GOG Games", "Quasimorph")]:
    if os.path.realpath(path) in shown:
        continue
    shown.add(os.path.realpath(path))
    entries = names(path)
    if entries is None:
        say(f"{path} -> missing")
        continue
    relevant = [n for n in entries if n.lower().startswith(("quasimorph", "goggame")) or n.lower().endswith((".exe", ".x86_64", ".sh"))]
    say(f"{path} -> exists; game files: {relevant}")

# --- Wine prefixes and game data -----------------------------------------------------------------------------------
heroic_prefixes = os.path.join(home, "Games", "Heroic", "Prefixes")
for folder, dirs, _ in os.walk(heroic_prefixes):
    depth = os.path.relpath(folder, heroic_prefixes).count(os.sep)
    if os.path.basename(folder) == "drive_c":
        parent = os.path.dirname(folder)
        if os.path.basename(parent) == "pfx":
            parent = os.path.dirname(parent)
        prefixes.append(("found under ~/Games/Heroic/Prefixes", parent))
        dirs[:] = []
    elif depth >= 3:
        dirs[:] = []

say()
say("== Wine prefixes ==")
seen = set()
for source, prefix in prefixes:
    if os.path.realpath(prefix) in seen:
        continue
    seen.add(os.path.realpath(prefix))
    say(f"{prefix} ({source}) -> {'exists' if os.path.isdir(prefix) else 'missing'}")
    for sub in ("", "pfx"):
        users_dir = os.path.join(prefix, sub, "drive_c", "users")
        users = names(users_dir)
        if users is None:
            continue
        shown_users = ["<user>" if u == user else u for u in users]
        say(f"  {os.path.join(sub, 'drive_c', 'users') if sub else 'drive_c/users'}: {shown_users}")
        for account in users:
            local_low = os.path.join(users_dir, account, "AppData", "LocalLow")
            data_dir = os.path.join(local_low, GAME_DATA)
            line = f"    {'<user>' if account == user else account}: AppData/LocalLow {'exists' if os.path.isdir(local_low) else 'missing'}"
            if os.path.isdir(local_low):
                line += f", {GAME_DATA} {'exists' if os.path.isdir(data_dir) else 'missing'}"
            say(line)
            if os.path.isdir(data_dir):
                say(f"      entries: {names(data_dir)}")

native_data = os.path.join(home, ".config", "unity3d", GAME_DATA)
say()
say(f"native Linux game data {native_data} -> {'exists' if os.path.isdir(native_data) else 'missing'}")
say("== end ==")
PY
