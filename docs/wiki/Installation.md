Download QMM from the [Releases page](https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases): the installer on Windows, the AppImage on Linux. Both update themselves when a new version comes out. QMM needs no .NET or other runtime; everything it needs is inside the download, apart from a few common Linux libraries.

## Which file to download

| System | File | Updates itself | Notes |
| --- | --- | --- | --- |
| Windows | `QuasimorphModManager-win-x64-Setup.exe` | yes | Recommended. Installs for your user only. |
| Windows | `QuasimorphModManager-win-x64-Portable.zip` | yes | Runs from any folder without installing. |
| Linux | `QuasimorphModManager-linux-x64.AppImage` | yes | Recommended. One file, nothing to install. |
| Linux | `QMM-<version>-linux-x64.tar.gz` | no, tells you about new versions | For systems where an AppImage can't run. |

`SHA256SUMS.txt` on the same page lists a checksum for every file, if you want to check your download.

## Windows

1. Download `QuasimorphModManager-win-x64-Setup.exe` and run it.
2. If Windows shows "Windows protected your PC", click **More info**, check that the app is Quasimorph Mod Manager, then click **Run anyway**. See the next section for why.
3. Choose the install folder. The default is `%LOCALAPPDATA%\Programs\Quasimorph Mod Manager`. No administrator rights are needed.
4. Choose whether you want a Start menu shortcut and a desktop shortcut (both are ticked by default).
5. Finish the installer. It can start QMM right away.

![The installer page with the Start menu and desktop shortcut boxes](images/S03.png)
Running the installer again over an existing install upgrades it and keeps your folder and shortcut choices. You normally don't need to: QMM updates itself (see [QMM updates and channels](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/QMM-updates-and-channels)).

**Portable zip:** unpack it into any folder you can write to and start `QMM.exe`. It updates itself like the installed version. To remove it, delete the folder.

### Why Windows warns about QMM

QMM's installer and app aren't code-signed, because a signing certificate costs money every year and QMM is a free project. Microsoft Defender SmartScreen and some antivirus programs warn about new unsigned programs. The warning goes away as more people run the same version. Download QMM only from this repository's Releases page, never from a link in a comment or a file host.

## Linux

1. Download `QuasimorphModManager-linux-x64.AppImage` and keep it where you like, for example in `~/Applications`.
2. Make it executable: in your file manager's file properties, or with `chmod +x QuasimorphModManager-linux-x64.AppImage`.
3. Start it.
4. In the first-run wizard's last step, choose whether QMM adds itself to your application menu (ticked by default) and to your desktop. You can change this later in **Settings → Desktop**.

If you move the AppImage, start it once from its new place and QMM points its menu entry and shortcut there.

### Libraries QMM needs

QMM brings its own .NET, but it needs a few system libraries that desktop installs usually have and minimal installs leave out:

| Distribution | Install with |
| --- | --- |
| Ubuntu 24.04 | `sudo apt install libicu74 libfontconfig1` |
| Debian 12 | `sudo apt install libicu72 libfontconfig1` |
| Fedora | `sudo dnf install libicu fontconfig` |
| Arch | `sudo pacman -S icu fontconfig ttf-dejavu` |

These are optional, for features you may not use right away:

- **Workshop browser:** WebKitGTK (`libwebkit2gtk-4.1-0` on Debian and Ubuntu, `webkit2gtk4.1` on Fedora, `webkit2gtk-4.1` on Arch). Without it QMM works, and the browser window tells you what to install.
- **SteamCMD** needs 32-bit libraries: `lib32gcc-s1` on Debian and Ubuntu, `glibc.i686 libstdc++.i686` on Fedora, `lib32-gcc-libs` on Arch (multilib).
- **AppImage:** it mounts itself with FUSE (package `fuse3`, preinstalled on most desktops). Without FUSE, start it with `APPIMAGE_EXTRACT_AND_RUN=1 ./QuasimorphModManager-linux-x64.AppImage`.

**tar.gz:** unpack it anywhere and start `QMM`. Keep the `Assets` folder next to it. This version doesn't update itself; when a new version is out, QMM shows it and opens the release page.

Playing under Wine, Proton or Heroic? See [Linux and Wine](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Linux-and-Wine).

## Where QMM keeps its data

Settings, mod lists, the download queue, logs, SteamCMD and the Workshop browser's cookies live in QMM's data folder, apart from the program, so they survive updates and reinstalls:

- Windows: `%LOCALAPPDATA%\QuasimorphModManager`
- Linux: `~/.local/share/quasimorph-mod-manager` (or `$XDG_DATA_HOME/quasimorph-mod-manager`)

This folder stays the same wherever you install QMM or unpack the portable zip: the install folder you pick holds only the program. To keep the data somewhere else, for example next to a portable copy on a USB drive, start QMM with `--app-data <folder>`, for example from a shortcut. The uninstaller never touches a folder chosen this way.

Your mods stay in the game's `mods` folder; QMM never moves them into its own folder.

## Uninstalling

Removing QMM never touches your installed mods.

- **Windows installer:** uninstall Quasimorph Mod Manager from **Settings → Apps → Installed apps**. The uninstaller asks whether to delete QMM's data too (the default is No). Files you put in the install folder yourself stay.
- **Windows portable zip:** delete the folder you unpacked it into, and the data folder above if you don't want to keep your settings.
- **Linux:** first untick both switches in **Settings → Desktop** and click Save, which removes the menu entry and the desktop shortcut. Then delete the AppImage (or the tar.gz folder), and the data folder above if you don't want to keep your settings.
