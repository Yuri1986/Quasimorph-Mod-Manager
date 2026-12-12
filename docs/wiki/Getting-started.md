The first time you start QMM, a setup wizard finds your game and downloads SteamCMD; after that the main window lists every mod in your `mods` folder. Setup takes a few minutes, most of it SteamCMD's first download.

## The setup wizard

The wizard has five steps, listed on its left. **Next** moves on, **Back** goes back, and **Skip for now** saves whatever is already valid and opens QMM with the missing parts marked.

![The wizard's Welcome step, with the step list on the left](images/S05.png)
1. **Welcome** says what QMM does and what setup asks for.
2. **Find your game** fills in three folders. QMM looks for them itself; check what it found, or use **Browse** to pick a folder. **Detect again** repeats the search.
   - **Game folder:** where Quasimorph is installed, the folder that holds `Quasimorph.exe` and `Quasimorph_Data`.
   - **Mods folder:** the `mods` folder inside the game folder. Leave it empty to use that default. If it doesn't exist yet, **Create folder** makes it.
   - **Game data folder:** where the game keeps its settings, saves and log. On Windows it is `%USERPROFILE%\AppData\LocalLow\Magnum Scriptum LTD\Quasimorph`. QMM only ever changes one file there, the game's mod settings (`modprefs.json`), and never touches your saves.
3. **Get SteamCMD:** click **Download SteamCMD**. QMM downloads it from Valve's server, checks it and lets it update itself, which can take a few minutes. You only need SteamCMD for Workshop mods; see [Steam Workshop and SteamCMD](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Steam-Workshop-and-SteamCMD).
4. **Pick a look:** Theme (System, Dark or Light) and an accent colour. The app changes at once, so you can try them.
5. **Ready** shows each setting with ✓ when it is fine and ✗ when something is missing, with a **Fix** button that takes you back to that step. On Linux it also offers to add QMM to your application menu.

![The Find your game step with all three folders found (✓)](images/S06.png)
![The Get SteamCMD step while SteamCMD downloads, with the progress bar](images/S07.png)
**Finish** is available once the game folder, mods folder and game data folder are valid. You can open the wizard again later from **Settings → Run first-run wizard**.

### Mods you installed before QMM

QMM lists mods that are already in your `mods` folder, however you installed them. For Workshop mods it can't tell which version you have, so after Finish it asks **"Existing mods found"**: **Yes, sync all** downloads each of them once from the Workshop and remembers the version, so update checks work from then on. **No, I'll choose** leaves them as they are; each one shows **Unknown baseline** with a **Sync** button.

![The "Existing mods found" question](images/S09.png)
## The main window

![The main window (same picture as on Home)](images/S01.png)
| Area | What it holds |
| --- | --- |
| **Top bar** | **Mod list ▾** (your saved lists), **Add mod ▾**, **Workshop** (the Workshop browser), **Updates** (with a count of mods that have an update), **Settings** (⚙) and **More ▾** for everything else |
| **Details panel** (left) | the selected mod's picture, title, author, source, update status, warnings, and buttons such as Open folder, Back up and Remove |
| **Inactive** | installed mods the game doesn't load; the button next to its header sorts it by name, author, install date or update date |
| **Active** | mods the game loads, top to bottom in load order; drag a row to move it |
| **Status bar** | **Log**, the current step of a running task, **Refresh**, **Discard changes**, **Apply to game** and **Launch game** |

Each row shows where the mod came from (Workshop, GitHub or local), its title, a **New** badge after you install it, an **Update** badge when a newer version exists and the mod isn't pinned, and ⚠ when something is wrong. Hover the ⚠ to see what. The search box above each list filters by title, mod name or Workshop ID.

Changes to the lists are staged: **Apply to game** writes them to the game, **Discard changes** throws them away. Picking a mod list is the exception: it is applied at once. See [Mod lists](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Mod-lists).

## Starting the game from QMM

**Launch game** starts Quasimorph from the game folder. If you start the game through a launcher (GOG Galaxy, Heroic, Wine), set **Settings → Game → Launch command**, for example `wine Quasimorph.exe` or `xdg-open heroic://launch/gog/1429058266`. With changes not applied yet, QMM asks whether to apply them first.

## When something is missing

If a folder QMM needs disappears (an unplugged drive, a moved game), a banner at the top says **Setup incomplete** and names it, with **Open settings**. Commands that need the missing folder show ⚠ and explain the problem when you click them; nothing is changed.

![The Setup incomplete banner with Open settings](images/S11.png)
## Settings

**Settings** (⚙) has these sections: **Game** (folders, launch command, game process names), **Downloads** (SteamCMD, Workshop browser start page, GitHub token), **Updates** (startup checks and the QMM update channel), **Appearance**, **Desktop** (Linux only) and **Logging**. Each value shows ✓ or ✗ and the reason under the box. **Save (n)** writes only the values you changed.

## What next

[Everyday use](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Everyday-use) walks through a normal session: adding and removing mods, choosing which ones load, applying the changes and starting the game.
