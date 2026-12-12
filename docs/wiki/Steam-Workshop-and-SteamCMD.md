QMM downloads Workshop mods with SteamCMD, Valve's command-line Steam client, logged in anonymously: you need no Steam account and never enter a password. You pick mods in QMM's built-in Workshop browser or by pasting links, they wait in a download queue, and **Download and install** fetches them all at once.

## SteamCMD

QMM doesn't include SteamCMD. When you click **Download SteamCMD** (in the setup wizard or in **Settings → Downloads**), QMM downloads Valve's own archive from Valve's server, checks that it is complete, unpacks it and lets it update itself. That takes a few minutes the first time. SteamCMD is Valve's software under Valve's terms.

- **Where:** by default in QMM's data folder (`steamcmd`). You can choose another folder in Settings.
- **Check SteamCMD** starts it once to prove that it works.
- **Repair:** if SteamCMD stops working, click **Download SteamCMD** again. It replaces SteamCMD's files and keeps everything else.
- QMM uses its own copy and deletes each mod from SteamCMD's download folder after installing it, so you don't keep two copies of every mod. Don't point it at a SteamCMD that another tool uses.
- On Linux, SteamCMD needs 32-bit libraries; QMM tells you which package to install if they are missing (see [Installation](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Installation)).

![Settings → Downloads with the SteamCMD card while SteamCMD starts](images/S21.png)
## The Workshop browser

Click **Workshop** in the top bar. The browser opens on the list of all Quasimorph mods; **Home** brings you back. You don't need to log in to browse, and it remembers Steam's cookies and age checks between sessions.

![The Workshop browser on the browse page, badges on the tiles, the queue on the right](images/S16.png)
- **Add to queue** in the toolbar adds the mod whose page is open. It always works, even if Steam changes its pages.
- On the browse pages, each tile carries a badge: **Add** (click to queue it), **– Queued** (click to take it off the queue) or **✓ Installed**. A mod's own page shows the same as a banner at the top.
- Steam's **Subscribe** buttons are hidden: subscribing needs the Steam client and does nothing for QMM.
- Only `steamcommunity.com` opens inside the browser. Other links open in your normal web browser.
- The queue is docked on the right, with **Clear** and **Download and install** at the bottom.

The badges depend on Steam's page layout. If Steam redesigns its pages they may disappear for a while; the toolbar button keeps working.

## Adding by link or ID

**Add mod ▾ → Workshop or GitHub link or ID...** takes one link or ID per line (commas work too), for example `https://steamcommunity.com/sharedfiles/filedetails/?id=<id>` or just the number. While you type, it shows how it read each line and which ones it will skip, and why.

![The Add by link or ID dialog](images/S17.png)
**Add to queue** queues them; **Add and download all** also starts the download. QMM checks each mod with Steam first and refuses items that belong to another game, no longer exist or were banned by Steam.

## Collections

A collection's link or ID works like a mod's. QMM asks what to do with it, showing how many of its mods you already have: **Add missing only** (the default), **Add all** or **Cancel**. A collection inside a collection isn't opened; add it on its own.

![The collection question](images/S19.png)
## Required items

Many Workshop pages list **Required items**, other mods this one needs. After you add a mod, QMM offers to queue its required items that you don't have and haven't queued: **Queue them** or **Not now**. If QMM can't read a mod's page (Steam limits how fast pages can be read), it says so, and you can check the mod's page yourself.

## The download queue

In the main window the queue is a strip above the status bar that shows only while something is queued. Each tile shows the mod, its ID and a status: **Queued**, **Installed** (you have it), **Update available**, **Pinned** (you have it and pinned it) or **Failed** with the reason. **×** removes a tile, a double-click opens its Workshop page. The queue is kept when you close QMM.

![The download queue with six mods, before Download and install](images/S18.png)
**Download and install** needs the game closed. It downloads every Workshop mod in a few SteamCMD runs, installs each into your `mods` folder and puts it in **Inactive** with a **New** badge. Failed mods stay in the queue with their reason; the others carry on. A pinned mod isn't downloaded: QMM keeps your copy, drops it from the queue and says so (see [Mod updates and backups](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Mod-updates-and-backups)).

While it runs, the queue's header shows a busy bar, the current step and a clock, for example "SteamCMD is downloading Workshop item 3348894966 (2 of 5) · 1:12". Tiles show **Waiting** or **Downloading**. SteamCMD reports its progress in bursts, so a step such as "Starting SteamCMD" can stay for a minute or more, especially on the first run when SteamCMD updates itself; the clock shows it is still working.

![The queue strip in the main window during Download and install, with the busy bar, the step and clock, and the tiles Downloading](images/S40.png)
New Workshop mods get a folder named `<Workshop ID> <title>`, for example `3348894966 Some Mod`. You can switch to just the ID in **Settings → Downloads → Mod folder naming**. An installed mod's folder is never renamed later.

## When Steam is busy

Steam sometimes answers a download with **Busy**. QMM tries once more right away, then waits 15 seconds and tries again. **Settings → Downloads → Retries when Steam is busy** sets how many of those waits it makes, from 0 to 5 (default 1). A mod that is still busy after that fails with "download failed (Busy)"; try again a few minutes later.

## Banned items

When Steam bans a Workshop item, QMM won't download it, and an installed copy shows **Banned on Workshop** with Steam's reason, even when you pinned it. A ban can mean malware: consider removing the mod.
