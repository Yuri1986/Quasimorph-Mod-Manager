QMM checks GitHub for a newer version of itself at every start and offers **Update now** or **Later**; the installer, the portable zip and the AppImage then update themselves and restart. The update channel in Settings decides whether you are offered only stable versions or also test builds.

## How an update works

When a newer version exists, QMM shows "QMM \<new> is available (you have \<current>)" with the release notes.

| Your copy | Update now |
| --- | --- |
| Windows installer, portable zip, Linux AppImage | downloads the update with progress, closes QMM, replaces it and starts the new version, which says "Updated to \<version>" |
| Linux tar.gz | opens the release page; download and unpack the new version yourself |

**Later** closes the prompt; the next start asks again. **More ▾ → Check for QMM updates** checks at any time. QMM won't update while it is installing or downloading mods; the button waits until that ends. Your settings, mod lists and queue are kept, because they live in QMM's data folder, not next to the program.

The check works without a GitHub account. It uses one of GitHub's 60 anonymous requests an hour per check; if you set a GitHub token for GitHub mods, QMM uses it here too.

## Version numbers

| Kind | Looks like | What it is |
| --- | --- | --- |
| Stable | `1.2.0` | a tested release, for everyone |
| Release candidate | `1.2.0-rc.1` | a version about to become stable, for players who want to help test |
| Developer build | `1.2.0-dev.7` | built automatically each night when QMM changed; may have rough edges |

Release candidates and developer builds are marked as pre-releases on the Releases page. When a stable version comes out, the older release candidates and developer builds below it are removed.

## Update channels

Pick the channel in **Settings → Updates → QMM update channel**:

| Channel | Offers | If none of those is published yet |
| --- | --- | --- |
| **Stable** (default) | the newest stable version | the newest release candidate, or else the newest developer build |
| **Release candidates** | the newest stable version or release candidate, whichever is higher | the newest developer build |
| **Developer builds** | the newest version of any kind | — |

The fallback applies only while a channel's own kinds don't exist at all, for example before the first stable release. Once a stable version is published, Stable offers only stable versions.

## Switching channel

Switching to a narrower channel never installs an older version. A copy on `1.2.0-rc.2` that you switch to Stable stays on it until a stable version higher than it comes out, normally `1.2.0`.

"Newest" means the highest version number, so a Developer copy on `1.2.0-rc.1` isn't offered `1.2.0-dev.10`, which counts as lower.

If you run a test build and something breaks, report it (see [Reporting issues](https://github.com/Yuri1986/Quasimorph-Mod-Manager/wiki/Reporting-issues)) and mention the exact version from **More ▾ → About QMM**.
