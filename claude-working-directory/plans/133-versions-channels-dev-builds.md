# 133 — Versions, update channels and developer builds

Jerzy's request (2026-12-06, project thread "Introduce semantic versioning with RC and dev builds"); decisions in
ADR 0013, process in `docs/releasing.md`.

## Asked

1. `vMAJOR.MINOR.PATCH` stable releases, by hand.
2. `-rc.N` release candidates, by hand; `-dev.N` developer builds after every merge to `main`.
3. Candidates and developer builds kept as history until the stable release, which deletes them and their files
   (Jerzy changed this from "only the newest is shown" on 2026-12-06).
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

1. Jerzy: tag ruleset excludes `v*-*` (`docs/releasing.md`, History and clean-up).
2. With Jerzy's OK: delete the old releases and tags (`v1.0.0-rc.1`, `v1.0.0-rc.2`); the merge itself publishes the first
   developer build.
