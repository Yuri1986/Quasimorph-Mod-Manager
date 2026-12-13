A mod you downloaded yourself, as a `.zip`, `.tar.gz` or `.tgz` file or as an unpacked folder, installs with **Add mod ▾ → From archive...** or **From folder...**, or by dropping it on QMM's main window. QMM finds every mod inside, installs it into your `mods` folder and puts it in **Inactive**. It installs straight away, without the download queue, so close the game first.

![The Add mod menu open](images/S36.png)
## Supported formats

| You have | Use |
| --- | --- |
| `.zip`, `.tar.gz`, `.tgz` | **From archive...**, or drop the files on the main window |
| An unpacked mod folder | **From folder...**, or drop the folder on the main window |
| `.7z`, `.rar` or another format | unpack it with your archive tool first, then **From folder...** |

**From folder** copies the folder and leaves the original where it is.

## Several archives at once

In the **From archive...** dialog you can select several files (Ctrl+click or Shift+click), or drop several files and folders on the main window. QMM asks about the game and shows the trust notice once, then imports them one after another. A mod pack among them still shows its list of mods.

If one archive fails, QMM carries on with the next. After the last one, a single summary lists the outcome. When everything worked it says **All mods installed** and lists every archive with its mods. Otherwise it lists:

- each archive and the mods installed from it,
- each archive or mod that failed, with the reason,
- archives that installed nothing, because you chose no mod or cancelled the question about a copy you already have.

The installed mods go to **Inactive**, like any other import.

## What QMM looks for

A mod is a folder with a `modmanifest.json` file in it. QMM looks through the whole archive or folder, at any depth, so an extra wrapping folder doesn't matter.

- **One mod:** QMM installs it.
- **Several mods** (a mod pack): QMM lists them with their names and where they sit in the archive. Tick the ones you want.
- **None:** QMM stops with "No modmanifest.json found". The file probably holds source code or something other than a game mod.

## Folder names and copies you already have

An imported mod's folder is named after the mod's internal name (`UniqueModName` in its manifest), for example `NBKRedSpy_ShowHunger`. Importing the same mod again reinstalls it in that folder and keeps your own settings files there.

If another folder already holds the same mod, for example a Workshop copy, QMM asks what to do:

- **Replace** installs the import and sends the other copy to the Recycle Bin or the Trash.
- **Keep both** installs it next to the other copy; both carry a warning until you remove one.
- **Cancel** changes nothing.

Replacing a Workshop or GitHub mod with an archive means QMM can no longer update it, and the question says so.

## Archive mods don't update

QMM can't know where an archive came from, so it never checks archive mods for updates; their status reads **Not updatable**. To update one, import the newer archive. If the mod is also on the Workshop or GitHub, installing it from there gets you updates.

## Safety checks

QMM unpacks archives into a temporary folder inside its data folder and deletes it afterwards. It refuses archives that try to write outside that folder or contain links, and stops at 2 GB of unpacked data or 50,000 files. The first time you import, QMM shows the trust notice described in [GitHub mods](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/GitHub-mods#trust-notice).

## Restoring a QMM backup

Backups made with QMM's **Back up...** are ordinary zip files. Import one with **From archive...** and QMM restores the mod with its original source, so a Workshop or GitHub mod keeps getting updates, and a pinned mod comes back pinned. See [Mod updates and backups](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Mod-updates-and-backups).
