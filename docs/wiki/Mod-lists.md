The Active list decides which mods the game loads and in what order; named mod lists let you keep several such sets and switch between them, or share one as a file. QMM writes your choice into the game's own mod settings when you click **Apply to game**, and when you pick a mod list.

## Active, Inactive and load order

Every mod in your `mods` folder is in exactly one of two lists:

- **Inactive:** installed, but the game doesn't load it. Newly installed mods start here. Folders without a valid `modmanifest.json` are listed here too and can't be activated.
- **Active:** the mods the game loads, in load order from the top. A mod lower in the list loads later.

| To | Do this |
| --- | --- |
| Activate mods | select them in Inactive and click **»**, double-click, or press Enter |
| Deactivate mods | select them in Active and click **«** |
| Move a mod in the load order | drag its row (by the ⋮⋮ grip or anywhere on it; an orange line shows where it will land), click **↑** / **↓**, press Alt+Up / Alt+Down, or right-click → **Move up** / **Move down** |
| Select several | Ctrl+click or Shift+click; a bar under the list offers Activate, Deactivate, Sync and Remove for all of them |
| Find a mod | type in the list's search box (title, mod name or Workshop ID); Esc clears it |

Deactivating a mod doesn't delete or move its folder.

## Sorting the Inactive list

The button right of the INACTIVE header shows the current order ("Name, A to Z") and opens a menu: **Name**, **Author**, **Installed** (when QMM installed the mod) or **Updated** (when the installed version was published), each in both directions. Mods without a date, for example ones you installed by hand, go to the end. Sorting by author looks the authors up first and shows "(looking up authors…)" meanwhile. QMM remembers the order for the next start.

The Active list has no sort button: its order is the load order, so you arrange it yourself or with Auto-sort.

![The Inactive sort menu open, with "Author, A to Z" ticked](images/S41.png)
## Apply to game and Discard changes

Every change in the lists is staged. **Apply to game (n)** in the status bar lights up in orange, counts the changes and writes them to the game's `modprefs.json` when you click it; it needs the game closed. With nothing waiting it reads a grey **Applied**. **Discard changes** drops the staged changes. Before every write, QMM keeps a dated backup copy of `modprefs.json` next to it (the last 10).

## Auto-sort and warnings

Mods name the other mods they need in their manifest. **Auto-sort**, above the Active list, moves each mod after the mods it depends on and leaves everything else in place. If two mods depend on each other in a circle, Auto-sort changes nothing and shows the circle, for example `A → B → A`. Auto-sort is staged too: check the result, then Apply to game.

A ⚠ on a row, counted under the Active list, means one of:

- a dependency that no active mod provides,
- a mod that loads before a mod it needs,
- two folders holding the same mod (see [Troubleshooting](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Troubleshooting)),
- a folder with no manifest or a broken one,
- the game failed to load the mod at the last start (from the game's `Player.log`).

## Named mod lists

**Mod list ▾** in the top bar shows your saved lists, with the current one ticked. A fresh install starts with an empty list called **Default**, which is current; every Apply to game stores the Active list in the current list, so the first one fills Default. Default can't be renamed or deleted, and deleting any other list switches back to it.

| Command | What it does |
| --- | --- |
| Pick a list | makes it current and applies it to the game at once: its mods become the Active list, in its order, and everything else becomes inactive. If the game is running, the list stays staged and Apply to game lights up. |
| **Save current as new list…** | stores the Active list under a new name, makes it current and applies it to the game |
| **New empty list…** | a list with no mods, applied at once: every mod becomes inactive in the game until you activate some and apply |
| **Copy current list** | stores a copy named `<name>_Copy` and makes it current |
| **Rename current list…** | renames it (not Default) |
| **Delete current list…** | deletes it and loads Default (not Default itself); changes not applied yet are discarded, and the confirmation says so |
| **Export to file…** | saves the Active list as a `.json` file to share |
| **Import from file…** | adds a list from such a file and loads it, like picking it |

If the Active list has changes that aren't applied yet when you pick, import or create a list, QMM asks **"Apply your changes first?"**: **Apply and switch** writes them to the current list and the game first, **Discard and switch** drops them, and **Cancel** changes nothing.

If nothing is waiting to be applied but the mods active in the game aren't the ones the current list holds (for example right after installing QMM, when Default is still empty), QMM asks **"Save the active mods first?"**: **Save and switch** stores them in the current list first, **Switch without saving** leaves the list as it is, and **Cancel** changes nothing. Picking the current list itself offers **Save to list** (keep the active mods and store them) or **Load list** (go back to the list as it was saved).

## Lists with mods you don't have

When a list names mods that aren't installed, for example one a friend exported, QMM first applies the mods you have, then lists the missing ones and offers **Queue for download** for those it can get from the Workshop or GitHub. Mods that were installed by hand can't be downloaded and are marked so. Once the queued mods are installed, they join the end of the Active list, staged until you apply.

## Removing mods

Right-click a mod → **Remove...**, the details panel's **Remove**, or select several and press **Delete**. After you confirm, the folders go to the Recycle Bin or the Trash and the mods leave the game's mod settings. This happens at once, not at Apply to game. Where the system trash can't be used (some network drives, for example), QMM moves the folder into a `trash` folder inside its data folder and tells you where.

## Clean up mod list

The game's mod settings keep entries for mods you deleted outside QMM. **More ▾ → Clean up mod list** removes entries whose mod is no longer installed and lists what it removed. It never runs by itself, and it refuses when it finds no mods at all, so an unplugged drive can't empty your load order.
