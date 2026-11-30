# Releasing QMM

How a release candidate (RC) and a stable release are made. The pipeline itself is in `docs/spec.md`, "Release
pipeline" (`.github/workflows/release.yml`); this page is the checklist around it.

Tags are permanent: the `v*` tag ruleset blocks deleting or moving them, and QMM's self-update trusts them. **Only
Jerzy pushes a tag.** Everything before the tag can be repeated as often as needed.

## Versions

- A release candidate is a SemVer pre-release of the coming version: `v0.1.0-rc.1`, `v0.1.0-rc.2`, ... SemVer orders
  them `0.1.0-rc.1 < 0.1.0-rc.2 < 0.1.0`, and identifiers compare numerically, so `rc.10` comes after `rc.9`.
- The stable release is the same version without the suffix: `v0.1.0`. It is built again from its own tag; nothing is
  "promoted" from the RC.
- `release.yml` publishes a tag with a `-` as a GitHub **pre-release** with the same assets as a stable release.

## Who is offered what

| Running copy | "Include QMM pre-releases" | Offered |
| --- | --- | --- |
| Stable (`0.1.0`) | off (default) | newer stable releases only; never an RC |
| Stable | on | the newest release, RC or stable |
| RC (`0.1.0-rc.1`) | either | the newest release, RC or stable: a pre-release copy always counts pre-releases, so testers get `rc.2` without changing the setting, and `0.1.0` once it is out |

- Velopack never downgrades: an RC tester who turns the setting off stays on the RC until a newer stable exists.
- While only pre-releases are published, a stable copy with the setting off finds nothing to offer. That is "up to
  date", not an error (GitHub answers 404 for `/releases/latest`).
- The check needs no GitHub account. Without a stored token it is anonymous (GitHub allows 60 requests an hour per IP
  address, and QMM makes one per start or menu check), and a manual copy re-asks with the cached `ETag`. A used-up
  limit is a failed check: a status-bar note at startup, an error dialog from the menu.

## RC checklist

1. **Freeze:** everything for the release is merged to `main`, CI is green on `main`, and the nightly run (Live, E2E,
   Docker, Steam markup check) is green or its failures are understood.
2. **Readiness:** run `/release-check 0.1.0-rc.1` (`.claude/commands/release-check.md`): clean `main`, unused tag,
   Definition of done, `--version` prints the version, asset names match the spec.
3. **Dry run:** run the Release workflow by hand (Actions → Release → Run workflow, on `main`). It builds, packs,
   smoke-tests and verifies every asset with version `0.0.1-dryrun.<n>` and creates no release. Download the
   artifacts if you want to try the installers.
4. **Tag (Jerzy):** `git tag v0.1.0-rc.1 origin/main && git push origin v0.1.0-rc.1`. The workflow creates the
   pre-release with generated notes.
5. **Check the release page:** marked "Pre-release", 15 assets plus `SHA256SUMS.txt`, notes readable.
6. **Smoke by hand** on Windows and Linux: the Setup.exe and the AppImage install and start; the plain archives start;
   Help → About shows `0.1.0-rc.1`.
7. **Self-update test (spec acceptance test 19) on RCs** instead of burning `v0.1.0` / `v0.1.1`:
   1. Install `rc.1` with the Velopack installer (Windows) and the AppImage (Linux); change a setting so you can see
      it survive.
   2. Tag `v0.1.0-rc.2` from `main` (Jerzy), after a real fix or a harmless change merged since `rc.1`.
   3. Start the `rc.1` install: the prompt offers `0.1.0-rc.2`; "Update now" shows progress, QMM closes and comes back
      as `rc.2`, shows "Updated to 0.1.0-rc.2", and the setting is unchanged.
   4. Start the plain-archive `rc.1`: the prompt appears with the manual-copy note, and "Update now" opens the
      `rc.2` release page without changing any file.
   5. "Later" goes on to the mod update check, and Help → Check for QMM updates offers it again (test 20).
   6. Record the result in the F22 report (`claude-working-directory/reports/122-self-update.md`).
8. **Feedback:** fixes go to `main` as usual; each round is a new `rc.N`.

## Stable release

1. The last RC passed the checklist and nothing but release notes changed since (otherwise make another RC).
2. `/release-check 0.1.0`, then Jerzy tags `v0.1.0`.
3. RC installs are offered `0.1.0` automatically (it is newer than any `0.1.0-rc.N`). Stable installs only ever see
   stable releases from now on.

## Known gaps

- Velopack copies show "This release has no release notes": `vpk pack` gets no notes, and the GitHub notes are only
  generated when the release is created. Manual copies show the GitHub notes.
- No delta packages yet: every update downloads the full package (spec, Release pipeline).
