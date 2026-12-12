QMM checks your Workshop and GitHub mods for updates at every start and lists the outdated ones in one dialog; nothing updates until you say so. A mod you want to keep as it is can be pinned, and a backup gives you a way back after a bad update.

## The update dialog

At startup, if any mod has an update, a dialog lists them, all ticked, each with its source, when you installed it, when it was updated and a link to its change notes.

- **Update all** or **Update selected** downloads and installs them. Close the game first.
- **Not now** closes the dialog. Nothing is remembered: the next start asks again.

![The Mod updates dialog with one mod ticked](images/S25.png)
To check at any time, click **Updates** in the top bar; its badge counts the mods with an update. A row with an update shows an **Update** badge, filled and with the update icon, and an Update button; hover the badge for a hint. A pinned mod never shows the badge. **More ▾ → Update all** checks and updates everything without the dialog. The startup check can be turned off in **Settings → Updates**.

While mods update, each one shows as a tile in the strip above the status bar: waiting, downloading, installing. The status bar shows the current step with a clock. A failed tile stays with its reason until the run ends.

## Which mods are checked

| Source | Checked | Counts as outdated when |
| --- | --- | --- |
| Steam Workshop | yes, unless pinned | Steam's "last updated" time is newer than the version QMM installed |
| GitHub | yes, unless pinned | a newer release than the installed one is published |
| Archive or folder | no | never; import a newer archive yourself |
| Installed by hand, no Workshop ID | no | never |

A Workshop mod installed by hand counts as a Workshop mod when its folder name starts with its Workshop ID, as in `3348894966 Some Mod`.

## Unknown baseline and Sync

For a Workshop mod that QMM didn't install, QMM doesn't know which version you have. Such mods show **Unknown baseline** and are left out of the update dialog, which would otherwise list them at every start. **Sync** downloads the current version once and remembers it; from then on updates work normally. Use the row's **Sync**, select several and click **Sync (n)**, or **More ▾ → Sync all unknown**.

## Pinning a mod

Pin a mod to keep the copy you have and stop QMM offering updates for it, for example when a new version breaks your game. Select the mod and, under **Version** in the details panel, click **Pin this version** (Workshop) or **Pin to this release** (GitHub). **Unpin** undoes it and checks for an update right away.

A pinned mod is left out of the update dialog, Update all, Sync and Sync all unknown. Its Status reads **Pinned**. When the Workshop has a newer upload, it reads **Pinned · newer version on the Workshop**; the row itself shows no Update badge, so the details panel is the only place you see it. Unpin the mod to update it. If a pinned Workshop mod is in the download queue, Download and install keeps your copy and says so.

The Steam Workshop keeps no old versions, so pinning can only hold the copy you already have; it can't take you back to an earlier one. For that, keep backups (below). A Steam ban still shows on a pinned mod.

## Statuses

| Status | Meaning |
| --- | --- |
| Up to date | the last check found nothing newer |
| Update available | a newer version exists; click Update |
| Unknown baseline | QMM doesn't know which version you have; click Sync |
| Removed from Workshop | Steam no longer offers the item; your copy keeps working |
| Banned on Workshop | Steam banned the item; a ban can mean malware, consider removing it |
| Release missing | the GitHub repository has no latest release any more |
| Pinned | you pinned the mod; Unpin to get updates |
| Pinned · newer version on the Workshop | pinned, and Steam has a newer upload; Unpin to get it |
| Not updatable | from an archive or installed by hand |

## What an update keeps

An update installs into the mod's existing folder, which is never renamed. Settings files you or the mod created there (`.txt`, `.ini`, `.cfg`, `.config`, `.json`, `.yaml`, `.yml`, `.toml`) are copied back when the new version doesn't bring its own. Other files the new version dropped, such as old DLLs, are not. The old folder goes to the Recycle Bin or the Trash, so you can still get files out of it.

If an update stops halfway, for example after a crash, QMM puts the old version back the next time it starts.

## Backing up mods

A backup is a zip file of the mod's folder plus a note of where the mod came from.

- **One mod:** select it and click **Back up...** in the details panel, or right-click it → **Back up...**. QMM asks where to save the zip.
- **Several mods:** select them and use the same command; QMM asks for a folder and saves one zip per mod.
- **All mods:** **More ▾ → Back up all mods...**.

Files are named `<folder> backup <date>.zip`. Backing up doesn't need the game closed.

## Restoring a backup

Use **Add mod ▾ → From archive...** and pick the backup. QMM installs the mod with its original source: a Workshop mod gets its Workshop ID back, so the next update check offers the newer version again; a GitHub mod keeps its repository. A backup of an archive mod restores as an archive mod. A pinned mod comes back pinned.

**After a bad update:** restore the backup you made before it, then pin the mod, so the next update check doesn't offer the broken version again.
