# 133 — Versions, update channels and developer builds

The maintainer's request (2026-12-06, project thread "Introduce semantic versioning with RC and dev builds"); decisions in
ADR 0013, process in `docs/releasing.md`.

## Asked

1. `vMAJOR.MINOR.PATCH` stable releases, by hand.
2. `-rc.N` release candidates, by hand; `-dev.N` developer builds after every merge to `main`.
3. Candidates and developer builds kept as history until the stable release, which deletes them and their files
   (the maintainer changed this from "only the newest is shown" on 2026-12-06).
4. Scheduled tests against the newest release of any kind.
5. Fewer release files: Windows only `Setup.exe` and the portable zip; drop the JSON files where possible.

## Done in this change

- App: setting "QMM update channel" (Stable / ReleaseCandidate / Developer) replaces "Include QMM pre-releases";
  `IUpdateChannelPolicy` (kinds by tag, widened to the running copy's kind); `ChannelGithubSource` (100 releases,
  filtered, top 3) for Velopack copies; `IGitHubReleaseClient.ListReleasesAsync` for manual copies.
- Scripts: `scripts/ci/versions.sh` (kind, next-dev, prune), `prune-releases.sh`, `latest-release.sh`;
  `previous-release.sh` by kind. Tests under `scripts/tests/`.
- Workflows: `dev-build.yml` (group 7); `build.yml` no longer on push; `release.yml` refuses other suffixes and prunes
  after a stable release; `nightly.yml` and `health.yml` on the newest release (`ref` input through the reusable
  workflows); assets trimmed (`packages.yml`, `verify-release-assets.sh`, `post-release.yml`).

## After merge

1. Maintainer: tag ruleset excludes `v*-*` (`docs/releasing.md`, History and clean-up).
2. With the maintainer's OK: delete the old releases and tags (`v1.0.0-rc.1`, `v1.0.0-rc.2`); the merge itself publishes the first
   developer build.

## Amendment (2026-12-06, after PR 68): developer builds from the nightly run

The maintainer: "I want Developer Build to be result of Nightly run, not Merge to main. Otherwise there would be too many
builds, but useful only most recent one."

- `dev-build.yml` is removed; `build.yml` runs on pushes to `main` again.
- `nightly.yml`: when `main`'s commit isn't the newest release's, compute the next developer version, run the full
  suite (packages dry run off) and `packages.yml` with that version (update + distros on), and publish the pre-release
  only when both are green; then post-release verification. Otherwise (main already released) a scheduled run skips
  unless the last scheduled run was red; a forced manual run re-tests the release, packages dry run on.
- Order chosen: test first, publish second, so the Developer channel never sees a build that failed a test.
- The "Developer build failed" issue is gone; "Nightly run failed" says whether a build was published.
