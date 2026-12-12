QMM installs a mod from a GitHub repository when the repository publishes the built mod as an archive attached to a release, and then offers each new release as an update. Paste the repository's link into **Add mod ▾ → Workshop or GitHub link or ID...**; no GitHub account is needed.

## Which repositories work

A repository works when its **Releases** page has a release with a `.zip`, `.tar.gz` or `.tgz` file that contains the mod: a folder with `modmanifest.json` and the mod's DLLs.

Most mod repositories hold only source code, which has to be built before the game can load it. QMM doesn't build mods. If a release has no archive, QMM offers the repository's source code download anyway, with a warning, and stops with an explanation if there is no `modmanifest.json` in it.

## Adding a GitHub mod

| Link you paste | What QMM installs | Updates |
| --- | --- | --- |
| `https://github.com/<owner>/<repo>` | the latest release | each new release |
| `https://github.com/<owner>/<repo>/releases` | the latest release | each new release |
| `https://github.com/<owner>/<repo>/releases/tag/<tag>` | that release | none: the mod is pinned |

The entry joins the download queue with a GitHub icon, `owner/repo`, the release and the file it will download. GitHub entries install after the Workshop ones, when you click **Download and install**, and show their progress in megabytes. They don't need SteamCMD.

The newest release wins: QMM takes the release GitHub marks as **Latest**. Drafts and pre-releases aren't used.

## Choosing the file

If a release has several archives, QMM asks which one to use and remembers your choice as a pattern, with the version numbers left out: picking `MyMod-1.4.2.zip` remembers `MyMod-*.zip`. Updates then pick the file by themselves and ask again only when the pattern no longer matches exactly one file.

If the archive holds several mods (a mod pack), QMM shows them with check boxes and installs the ones you tick. See [Archives and folders](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Archives-and-folders).

## Pinned releases

A pinned mod stays on its release and isn't offered updates. The details panel of a GitHub mod has, under **Status**:

- **Unpin**, which checks the repository at once and shows **Update available** when there is a newer release;
- **Pin to this release**, which keeps the mod on the release it has now.

![The details of a GitHub mod with an update: the Newer version available banner, the Status row with the installed and the new release, and Pin to this release](images/S24.png)
## GitHub's rate limit and the optional token

Without an account, GitHub allows 60 requests an hour from one internet address. QMM uses one request per repository per check, remembers GitHub's answers and asks only whether they changed, which GitHub doesn't count. Most players never reach the limit.

If you do, QMM says when the limit resets and offers to **Wait** or **Stop now**. To raise the limit, create a fine-grained personal access token on GitHub with no permissions at all and enter it in **Settings → Downloads → GitHub token**. QMM stores it protected by your system account (never in `settings.json`), sends it only to GitHub's API and never writes it to the log.

## Trust notice

The first time you install from GitHub or from an archive, QMM reminds you that a mod runs code with the game's permissions, and that you should install only from sources you trust. **Continue** goes on and the notice doesn't show again; **Cancel** stops the install.

![The one-time trust notice](images/S23.png)
Workshop mods carry the same risk. A GitHub repository you found in a comment or forum post deserves the same care as any download.
