# 0013 — Versions, update channels and developer builds

- Date: 2026-12-06
- Status: decided by the maintainer on 2026-12-06 (project thread "Introduce semantic versioning with RC and dev builds");
  accepted when the maintainer merges it
- Amends: ADR 0007 (pre-releases), ADR 0011 (Nightly publishes the developer build; groups 2 and 4 test the newest
  release)
- Amended 2026-12-06 by the maintainer, after PR 68: developer builds come from the nightly run, not from every merge to
  `main` ("otherwise there would be too many builds, but useful only most recent one"). The first version had a
  group 7, `dev-build.yml`, on every push to `main`; it is gone.
- Amended 2026-12-08 by the maintainer: a developer build is published only when what QMM ships changed since the newest
  developer build or stable release ("changes to documentation, mds etc, while can run Nightly, should not release
  new developer version for what is basically the same application"). See "Workflows".
- Amended 2026-12-11 by the maintainer: the comparison is with the newest release of any kind, release candidates included
  ("Next nightly run should not build now dev build, as all fixes are in rc (or stable) version"), and a version that
  needs a person comes as a workflow input, not the repository variable `QMM_NEXT_VERSION` ("I will not set next
  version after stable release. I need user input if any is needed").
- Amended by: ADR 0023 (CodeQL is GitHub's default setup and no longer scans a release)

## Context

Until now QMM had two kinds of release: stable `vX.Y.Z` and release candidates `vX.Y.Z-rc.N`, both started by hand
(Actions → Release). The "Include QMM pre-releases" setting decided whether pre-releases counted as updates, and a
release candidate copy always counted them. The maintainer wants:

1. Stable releases `vMAJOR.MINOR.PATCH`: major for incompatible changes, minor for backward-compatible features, patch
   for fixes only. Started by hand.
2. Release candidates `vX.Y.Z-rc.N` of the coming version, started by hand. Stable enough to run, may have bugs.
3. Developer builds `vX.Y.Z-dev.N` of the coming version, published automatically: at most one per night, by the
   nightly run, when `main` changed. May still have bugs, but passed every automated test.
4. Release candidates and developer builds are kept as history until the stable release, which deletes them and their
   assets (maintainer, 2026-12-06: "until full release we need to build history just in case").
5. Every scheduled test runs against the newest version, whatever its kind.
6. Fewer release files: Windows keeps only `Setup.exe` and the portable zip; the JSON files go where possible.

## Decision

### Versions

- The version kind comes from the tag alone (`scripts/ci/versions.sh kind`): no suffix is stable, `-rc.N` a release
  candidate, `-dev.N` a developer build. `release.yml` refuses anything but stable and `-rc.N`; developer builds come
  only from `nightly.yml`.
- A developer build's `X.Y.Z` is the version the next release is meant to have (`versions.sh next-dev`): the open
  release candidate's (or an earlier developer build's) version if there is one above the newest stable release, so
  developer builds never go down, else the newest stable release with the patch number + 1, or the manual Nightly run's `next_version` input when it is higher (amended 2026-12-11:
  the maintainer won't set a repository variable after a release, so a version that needs a person comes as a workflow input;
  a minor or major line usually starts with its first RC, made with the Release workflow's version input). `N`
  counts up per `X.Y.Z` from the existing tags.
- Every release is built from `main`, so publication order is code order.

### Update channels

The setting "QMM update channel" replaces "Include QMM pre-releases":

| Channel | Offers |
| --- | --- |
| Stable (default) | stable releases |
| Release candidates | stable releases and release candidates |
| Developer builds | stable releases and developer builds |

- **Revised 2026-12-09 (maintainer):** the table and the two points below it are replaced by fallbacks, and the check uses
  the setting as it is (no widening to the running copy's own kind any more). Stable offers the newest stable
  release, without any the newest release candidate, without any the newest developer build. Release candidates
  offers the newest stable release or release candidate, without either the newest developer build. Developer offers
  the newest release of any kind, release candidates included. A channel falls back only while none of its preferred
  kinds is published at all, so nobody is left without updates before the first stable release
  (`IUpdateChannelPolicy.Eligible`). Both install kinds now list 100 releases; the Stable channel no longer asks
  `/releases/latest`, which can't fall back.
- (Superseded 2026-12-09) The check used the setting widened to the running copy's own kind
  (`IUpdateChannelPolicy.Resolve`): a release candidate copy used at least Release candidates, a developer build (or a
  dry-run build) Developer builds.
- (Superseded 2026-12-09, the ordering problem stays) **Developer builds don't see release candidates.** SemVer orders `1.1.0-dev.7` below `1.1.0-rc.1` (`dev` < `rc`),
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

- **Nightly (`nightly.yml`) publishes the developer build.** When `main`'s commit isn't the newest release's yet, it
  runs the full suite on it and builds the assets with the next developer version, with all their package tests
  (install, start, self-update to a local higher build, uninstall, distros). Only when all of that is green does it
  publish the pre-release on the tested commit, then runs post-release verification against the previous developer
  build. Test first, publish second: a red night publishes nothing, so a Developer-channel copy is never offered a
  build that failed a test, and the newest release is always one the nightly run checked. Publishing first and
  testing the published build would have put broken builds in front of self-updating copies until the next night.
  A scheduled run runs the full suite every night, also when `main` is already released and unchanged (2026-12-11,
  the maintainer: the Live, E2E and package tests catch changes on Steam's, SteamCMD's and GitHub's side, which need no commit
  here; until then an unchanged `main` skipped the night). A manual run always
  tests and also publishes when `main` isn't released yet, so a developer build can be had before the night.
- **Only app changes publish (2026-12-08).** The nightly run publishes a developer build only when a path on an
  allowlist changed between the newest published release of any kind and `main` (amended 2026-12-11: release
  candidates count too; they were left out while Developer copies never saw them, which stopped with the channel
  rules of 2026-12-09, and an RC or stable release that carries the fixes of the last developer build must not be
  followed by a developer build of the same app)
  (`scripts/ci/app-changed.sh`): `src/`, `Directory.Build.props`, `Directory.Packages.props`, `global.json`, the
  solution, the Windows installer script and `packages.yml`, which builds and packs the assets. Docs, Markdown, tests,
  CI scripts, other workflows and the Docker test image alone still run the full suite (with a dry-run package build)
  but publish nothing, so Developer copies aren't asked to update to the same app. The comparison is with that
  release, not with the previous night, so an app change is never lost behind a later docs-only night. An allowlist,
  not a blocklist: a new kind of file publishes nothing until it is added, which is the cheaper mistake. A manual
  run's `force_release` input publishes a developer build anyway (for example to try the self-update). Dependabot
  bumps of package versions publish, except (amended 2026-12-30, the maintainer) when only the `Tests` group of
  `Directory.Packages.props` changed: v1.0.2-dev.1 was a developer build of v1.0.1's app with a newer TUnit. The
  `Analyzers` group still counts. `scripts/tests/app-changed.test.sh` fails when a project in `src` uses a package
  from the `Tests` group.
  `build.yml` runs on pushes to `main` again for a quick signal.
- **Release (`release.yml`)**: as before, plus a final step that prunes (`scripts/ci/prune-releases.sh`) after
  post-release verification. For a stable release it deletes the release and tag of every release candidate and
  developer build below it; for a release candidate it deletes nothing.
- **Weekly health** runs the package, licence and Steam markup checks on that tag;
  CodeQL and the link check stay on `main`, whose code and docs the Security tab and repository page show (since
  2026-12-07 CodeQL also scans a release's tag, and Health fails while a fix on `main` is not released yet; since
  2026-12-08 that is the newest stable release or release candidate, not a developer build; all of this CodeQL part
  ended with ADR 0023). The reusable workflows took a `ref` input for this, which no caller used; it was removed on
  2026-12-13 because CodeQL flagged checking out a caller-chosen ref as possible cache poisoning (code scanning
  alert 1).
- Post-release verification updates from the previous release of the same kind (`scripts/ci/previous-release.sh`).

### Release files

Per release: `QuasimorphModManager-win-x64-Setup.exe`, `QuasimorphModManager-win-x64-Portable.zip`,
`QuasimorphModManager-linux-x64.AppImage`, `QMM-<v>-linux-x64.tar.gz`, per RID `QuasimorphModManager-<v>-<rid>-full.nupkg`
and `releases.<rid>.json`, and `SHA256SUMS.txt` (GitHub adds the source archives). Gone: the plain Windows zip (Windows
users always get a self-updating copy), `assets.<rid>.json` (vpk's upload metadata) and `RELEASES-<rid>` (the old
Squirrel format); no installed copy reads them. `releases.<rid>.json` and the `.nupkg` files stay: they are Velopack's
update feed and package, and without them no installed copy would ever be offered an update.

## Consequences

- Prerelease tags must be deletable: the `v*` tag ruleset excludes `v*-*` (the maintainer's step, `docs/releasing.md`). Stable
  tags stay protected. Without that exclusion pruning deletes the releases (and their assets) and warns about each
  tag it couldn't delete.
- A day with several merges gives one developer build, of the night's `main`; a merge's own build waits up to a day
  (or a manual Nightly run). Runner time is free on a public repository either way.
- More than 100 releases between two stable releases would push the oldest out of the listing. The highest offered
  versions are the newest of their kind, so this only matters if a release candidate is followed by more than about
  100 nights of developer builds before the next candidate or stable release.
- Copies of `1.0.0-rc.1` and `rc.2` predate this and use Velopack's own source with pre-releases: they ignore developer
  builds of `1.0.0` (lower than `rc.2`) but would take a developer build above `1.0.0`. They are only the maintainer's test
  installs; install `rc.3` or newer over them.
