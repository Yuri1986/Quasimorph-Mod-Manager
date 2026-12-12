Most problems show up as a message that names the cause; this page explains the common ones and where to look when there is no message. When an operation refuses to run, QMM has changed nothing.

## "Quasimorph is running"

Installing, updating, removing, Apply to game and picking a mod list need the game closed. Close Quasimorph and try again.

![The "Quasimorph is running" message](images/S32.png)
If the game is closed and QMM still says it runs, a game process may still be shutting down; wait a few seconds. Under Wine, a hung `Quasimorph.exe` process can stay behind; end it in your system monitor.

## "Setup incomplete" or a ⚠ on a command

A folder QMM needs is missing or wrong: a drive was unplugged, the game was moved, or setup was skipped. The banner and the message name the setting and the reason. Click **Open settings**, fix the folder, and save. See [Getting started](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Getting-started).

## SteamCMD problems

| Message | What to do |
| --- | --- |
| SteamCMD can't start because system libraries are missing | Linux: install the 32-bit libraries the message names (see [Installation](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Installation#libraries-qmm-needs)), then **Check SteamCMD** |
| SteamCMD exited with code N | click **Download SteamCMD** to reinstall it over the old copy |
| The SteamCMD archive is damaged | the download was cut short; try again |
| download failed (Busy) | Steam is busy; try again in a few minutes, or raise **Retries when Steam is busy** |
| A mod fails with another reason | the item may be removed or hidden on Steam; open its Workshop page |

The download step can stay on "Starting SteamCMD" for a minute or more, especially the first time, while SteamCMD updates itself; the clock next to it shows it is still working. SteamCMD's full output is in the log.

## The Workshop browser is blank

- **Windows:** the browser uses Microsoft Edge WebView2, which Windows 10 and 11 normally include. If it is missing, the window says so; install the WebView2 Runtime from Microsoft.
- **Linux:** install WebKitGTK (see [Linux and Wine](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Linux-and-Wine)).
- **Badges missing, page fine:** Steam may have changed its pages. The toolbar's **Add to queue** still works. Please report it.

You can always add mods without the browser, with **Add mod ▾ → Workshop or GitHub link or ID...**.

## A mod doesn't load in the game

Start the game once, close it, and click **Check Player.log** under the Active list. QMM reads the game's log and shows each mod that failed to load at the last start, with the game's reason and a hint. **Show mod** selects it; **Open Player.log** opens the whole log.

![The Player.log check dialog (here with no failed mod)](images/S33.png)
Common causes:

- **A missing dependency:** the reason mentions another mod's file, for example `Could not load file or assembly 'MCM'`. Install and activate that mod, then **Auto-sort**.
- **Wrong order:** a mod loads before one it needs. **Auto-sort**, then Apply to game.
- **Two copies of one mod:** see the next section.
- **An outdated mod** after a game update: check for mod updates, or ask the mod's author.

## Two copies of the same mod

If two folders hold the same mod (for example one you installed by hand and a Workshop copy), both rows show a duplicate warning. Select the copy you want to keep and click **Keep this copy** in the details panel; the others go to the Recycle Bin or the Trash.

QMM also stops you before it makes a duplicate: when a mod you add has the same mod name as one already installed, it asks **Replace** (the old folder goes to the trash), **Keep both** (both copies then show the warning) or **Cancel**.

## Settings or lists were reset

If one of QMM's own files (settings, mod lists, the download queue) can't be read, QMM renames it to `<name>.corrupt-<date>` in its data folder, starts fresh and says so in the status bar. Nothing is deleted: you or a bug report can still use the renamed file. A file written by a newer QMM is left alone; update QMM to use it.

## Logs

- **Log** in the status bar opens the log drawer: what QMM and SteamCMD did in this session, newest first, with filters for warnings and errors. **Copy** and **Export to file…** save what it shows.
- **More ▾ → Open log folder** opens the folder with one log file per start, kept 14 days by default.
- For more detail, set **Settings → Logging → Log level** to **Full**, repeat what went wrong, and set it back.

![The log drawer, filtered to warnings](images/S34.png)
Logs contain folder paths and mod names, never your GitHub token.

## Frequently asked questions

**Does QMM need my Steam account?** No. SteamCMD logs in anonymously, and QMM never asks for Steam credentials.

**Does QMM touch my saves?** No. In the game's data folder it only changes the mod settings file (`modprefs.json`), with a backup first, and reads `Player.log`.

**Can I still add mods by hand?** Yes. QMM lists every folder in `mods`, however it got there. You can also import them with **From folder...**.

**Can I go back to an older version of a Workshop mod?** Only from a backup: the Workshop keeps no old versions. Back up mods before updating, and pin a mod to stop updates (see [Mod updates and backups](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Mod-updates-and-backups)).
