A normal session with QMM is: start QMM, take any updates, add or remove mods, choose which mods load and in what order, click **Apply to game**, then **Launch game**. Your changes to the lists don't reach the game until you apply them. The one exception is picking a mod list, which is applied at once (see [Mod lists](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Mod-lists)).

![The main window (same picture as on Home)](images/S01.png)
## 1. Start QMM and take updates

When QMM starts, it reads your `mods` folder, then checks for a new version of QMM and for mod updates. If any of your mods has an update, a dialog lists them, all ticked: **Update all**, **Update selected** or **Not now**. Not now asks again at the next start. See [Mod updates and backups](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Mod-updates-and-backups).

## 2. Close the game

QMM refuses to change mods while Quasimorph is running, because the game holds its mod files open. You can browse and fill the download queue with the game open; close it before you install, remove or apply.

## 3. Add mods

1. Click **Workshop** to open the Workshop browser. On a mod's page, click **Add to queue** in the toolbar, or click the **Add** badge on a tile in the list.
2. Or use **Add mod ▾ → Workshop or GitHub link or ID...** and paste one or more links.
3. The mods collect in the download queue, a strip above the status bar. Click **Download and install**. A busy bar and a clock show that the download is running.
4. New mods appear in **Inactive** with a **New** badge. They don't load until you activate them.

![The download queue with six mods, before Download and install](images/S18.png)
Files you downloaded yourself go through **Add mod ▾ → From archive...** (you can select several archives at once) or **From folder...** (see [Archives and folders](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Archives-and-folders)).

## 4. Remove mods you don't want

Right-click a mod and choose **Remove...**, or select several and press **Delete**. After you confirm, the folder goes to the Recycle Bin (Windows) or the Trash (Linux), so you can get it back. Removing takes effect at once, without Apply to game.

To stop a mod loading but keep it installed, deactivate it instead (next step).

## 5. Choose which mods load, and in what order

- **»** moves the selected mods from Inactive to the end of Active. **«** moves them back. Double-click and Enter work too.
- The Active list is the load order, top first. To move a mod, press its row (the ⋮⋮ grip on the left, or anywhere on the row), drag it up or down and let go. An orange line shows where it will land, and the list scrolls when you drag near its top or bottom. Letting go outside the list changes nothing. Without a mouse, use **↑** and **↓**, **Move up** / **Move down** in the row's right-click menu, or Alt+Up / Alt+Down.
- **Auto-sort**, above the Active list, puts every mod after the mods it depends on and keeps everything else where it is.
- A ⚠ on a row means something needs a look: a missing dependency, a mod loading before one it needs, or two copies of the same mod. Hover it to see which.

To find a mod in a long Inactive list, sort it with the button next to the INACTIVE header: by name, author, install date or update date. QMM remembers your choice. The Active list has no sort button, because its order is the load order.

## 6. Apply to game

**Apply to game (n)** in the status bar lights up in orange and shows how many changes are waiting. Click it to write them to the game; the button then reads a grey **Applied**. **Discard changes** throws them away and goes back to what the game has now.

Applying also stores the Active list in your current mod list ("Default" until you make others). See [Mod lists](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Mod-lists).

## 7. Launch the game

Click **Launch game**. If you have changes that aren't applied yet, QMM asks "Apply changes before launching?"

![The question Apply and launch / Launch without applying / Cancel](images/S38.png)
If a mod fails to load, come back to QMM: **Check Player.log** under the Active list shows the game's own error for that mod. See [Troubleshooting](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Troubleshooting).

## What needs the game closed

| Needs the game closed | Works with the game running |
| --- | --- |
| Download and install, Update, Sync | Browsing the Workshop, adding to the queue |
| Apply to game, picking a mod list | Moving and sorting mods in the lists before you apply |
| Remove, Clean up mod list | Check for mod updates |
| From archive, From folder | Back up, Open mods folder, Launch game |
