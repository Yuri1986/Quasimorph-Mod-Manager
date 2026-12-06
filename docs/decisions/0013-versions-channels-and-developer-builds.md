# 0013 — Versions, update channels and developer builds

- Date: 2026-12-06
- Status: decided by Jerzy on 2026-12-06 (project thread "Introduce semantic versioning with RC and dev builds");
  accepted when Jerzy merges it
- Amends: ADR 0007 (pre-releases), ADR 0011 (adds group 7, Developer build; groups 2 and 4 test the newest release)

## Context

Until now QMM had two kinds of release: stable `vX.Y.Z` and release candidates `vX.Y.Z-rc.N`, both started by hand
(Actions → Release). The "Include QMM pre-releases" setting decided whether pre-releases counted as updates, and a
release candidate copy always counted them. Jerzy wants:

1. Stable releases `vMAJOR.MINOR.PATCH`: major for incompatible changes, minor for backward-compatible features, patch
   for fixes only. Started by hand.
2. Release candidates `vX.Y.Z-rc.N` of the coming version, started by hand. Stable enough to run, may have bugs.
3. Developer builds `vX.Y.Z-dev.N` of the coming version, published automatically after every merge to `main`. May be
   broken.
4. Release candidates and developer builds are kept as history until the stable release, which deletes them and their
   assets (Jerzy, 2026-12-06: "until full release we need to build history just in case").
5. Every scheduled test runs against the newest version, whatever its kind.
6. Fewer release files: Windows keeps only `Setup.exe` and the portable zip; the JSON files go where possible.

## Decision

### Versions

- The version kind comes from the tag alone (`scripts/ci/versions.sh kind`): no suffix is stable, `-rc.N` a release
  candidate, `-dev.N` a developer build. `release.yml` refuses anything but stable and `-rc.N`; developer builds come
  only from `dev-build.yml`.
- A developer build's `X.Y.Z` is the version the next release is meant to have (`versions.sh next-dev`): the open
  release candidate's (or an earlier developer build's) version if there is one above the newest stable release, so
  developer builds never go down, else the newest stable release with the patch number + 1, or the repository variable `QMM_NEXT_VERSION` when it is higher (Jerzy sets it to, say, `1.1.0`
  under Settings → Secrets and variables → Actions → Variables when the next release is a minor or major one). `N`
  counts up per `X.Y.Z` from the existing tags.
- Every release is built from `main`, so publication order is code order.

### Update channels

The setting "QMM update channel" replaces "Include QMM pre-releases":

| Channel | Offers |
| --- | --- |
| Stable (default) | stable releases |
| Release candidates | stable releases and release candidates |
| Developer builds | stable releases and developer builds |

- The check uses the setting widened to the running copy's own kind (`IUpdateChannelPolicy.Resolve`): a release
  candidate copy uses at least Release candidates, a developer build (or a dry-run build) Developer builds. Testers
  get the next build of their kind without changing anything.
- **Developer builds don't see release candidates.** SemVer orders `1.1.0-dev.7` below `1.1.0-rc.1` (`dev` < `rc`),
  even when dev.7 was built after rc.1. A developer copy that took rc.1 would be offered no developer build of 1.1.0
  until 1.1.0 itself. Kept apart, each channel's versions only ever go up: developer builds of a version are numbered
  upwards, and the stable release is above all of them.
- Velopack's `GithubSource` reads only the ten newest releases, and with pre-releases the feed of every one of them;
  with the history kept, ten developer builds would hide the newest release candidate or stable release. QMM's
  `ChannelGithubSource` (a subclass) lists 100 releases, keeps those the channel offers by tag, and hands Velopack the
  three highest, whose feeds it reads as before. Manual copies list 100 releases too and take the highest offered tag;
  the Stable channel still asks `/releases/latest`.
- Velopack's channel stays the RID; the update channel is QMM's choice of releases, not a Velopack channel. Separate
  Velopack channels per kind were considered: a copy can't switch channels without a reinstall, and an RC tester
  could never be offered the stable release, which lives in another channel.

### Workflows

- **Group 7, Developer build (`dev-build.yml`)**, on every push to `main`: the build group (`build.yml`, which no
  longer runs on pushes itself), the version, the assets with install/start/uninstall tests (`packages.yml` without
  the self-update and distro steps), the pre-release, and post-release verification against the previous developer
  build. A newer push cancels a run in progress. A failure opens "Developer build failed".
- **Release (`release.yml`)**: as before, plus a final step that prunes (`scripts/ci/prune-releases.sh`) after
  post-release verification. For a stable release it deletes the release and tag of every release candidate and
  developer build below it; for a release candidate it deletes nothing.
- **Nightly (`nightly.yml`)** tests the newest published release of any kind (`scripts/ci/latest-release.sh`): the full
  suite on its tag and post-release verification of its downloaded files. It skips when nothing was published since
  the last green scheduled run started. **Weekly health** runs the package, licence and Steam markup checks on that tag;
  CodeQL and the link check stay on `main`, whose code and docs the Security tab and repository page show. The
  reusable workflows take a `ref` input for this.
- Post-release verification updates from the previous release of the same kind (`scripts/ci/previous-release.sh`).

### Release files

Per release: `QuasimorphModManager-win-x64-Setup.exe`, `QuasimorphModManager-win-x64-Portable.zip`,
`QuasimorphModManager-linux-x64.AppImage`, `QMM-<v>-linux-x64.tar.gz`, per RID `QuasimorphModManager-<v>-<rid>-full.nupkg`
and `releases.<rid>.json`, and `SHA256SUMS.txt` (GitHub adds the source archives). Gone: the plain Windows zip (Windows
users always get a self-updating copy), `assets.<rid>.json` (vpk's upload metadata) and `RELEASES-<rid>` (the old
Squirrel format); no installed copy reads them. `releases.<rid>.json` and the `.nupkg` files stay: they are Velopack's
update feed and package, and without them no installed copy would ever be offered an update.

## Consequences

- Prerelease tags must be deletable: the `v*` tag ruleset excludes `v*-*` (Jerzy's step, `docs/releasing.md`). Stable
  tags stay protected. Without that exclusion pruning deletes the releases (and their assets) and warns about each
  tag it couldn't delete.
- Every merge to `main` costs a packaging run (about 15 minutes of runner time on both systems), free on a public
  repository.
- More than 100 releases between two stable releases would push the oldest out of the listing. The highest offered
  versions are the newest of their kind, so this only matters if a release candidate is followed by more than about
  100 developer builds before the next candidate or stable release.
- Copies of `1.0.0-rc.1` and `rc.2` predate this and use Velopack's own source with pre-releases: they ignore developer
  builds of `1.0.0` (lower than `rc.2`) but would take a developer build above `1.0.0`. They are only Jerzy's test
  installs; install `rc.3` or newer over them.
