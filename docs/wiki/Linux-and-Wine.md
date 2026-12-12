On Linux, QMM runs natively and manages the Windows (GOG) version of Quasimorph running under Wine or Proton, for example through the Heroic launcher. QMM finds a Heroic install by itself; for Lutris, Bottles or plain Wine you set the folders once by hand.

## What QMM needs to know

| Setting | Under Wine or Proton it is |
| --- | --- |
| Game folder | the folder with `Quasimorph.exe` and `Quasimorph_Data`, wherever the launcher installed the game |
| Mods folder | `mods` inside the game folder (QMM finds it whatever its capitalisation) |
| Game data folder | inside the Wine prefix: `<prefix>/drive_c/users/<user>/AppData/LocalLow/Magnum Scriptum LTD/Quasimorph` |
| Launch command | how your launcher starts the game (below) |

The game data folder appears only after the game has run once in that prefix. Start the game once before you set up QMM.

## Heroic

QMM reads Heroic's GOG library and per-game settings, for both the normal and the Flatpak version of Heroic, and fills in:

- the **game folder** from Heroic's install list,
- the **game data folder** from the game's Wine prefix, looking under every user in it (Proton uses `steamuser`) and also inside a `pfx` folder.

It also looks in `~/Games/Heroic/Quasimorph` and `~/GOG Games/Quasimorph`.

To start the game through Heroic from QMM, set **Settings → Game → Launch command** to:

```
xdg-open heroic://launch/gog/1429058266
```

## Lutris, Bottles and plain Wine

QMM doesn't detect these. In the wizard or in **Settings → Game**, use **Browse** to pick:

1. the game folder inside the prefix or wherever you installed the game;
2. the game data folder, `drive_c/users/<user>/AppData/LocalLow/Magnum Scriptum LTD/Quasimorph` inside the prefix;
3. a launch command. For plain Wine, `wine Quasimorph.exe` works, because QMM runs the command from the game folder. For Lutris or Bottles, use the command line or desktop shortcut command that your launcher offers for the game.

A part of the launch command that contains spaces goes in double quotes.

## Is the game running?

QMM refuses to change mods while the game runs. Under Wine or Proton it recognises the game by a process whose command line contains `Quasimorph.exe`. If you renamed the executable, add its name in **Settings → Game → Game process names**.

## Menu entry and desktop shortcut

The AppImage and tar.gz install nothing by themselves. In the wizard's last step, or in **Settings → Desktop**, QMM can add itself to your application menu and put a shortcut on your desktop. They point to wherever the AppImage is; if you move it, start it once from the new place and QMM updates them. Untick the switches in Settings → Desktop and click Save to remove them again. QMM only ever touches entries it made itself.

## Workshop browser on Linux

The built-in Workshop browser uses WebKitGTK. If it isn't installed, the browser window names the package to install instead of showing Steam; everything else in QMM, including adding mods by link, keeps working. Install the package and open the browser again; no restart is needed.

For the other libraries QMM and SteamCMD need, see [Installation](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Installation#libraries-qmm-needs).
