# Releasing QMM

How a release candidate (RC) and a stable release are made. The pipeline itself is in `docs/spec.md`, "Release
pipeline" (`.github/workflows/release.yml`); this page is the checklist around it.

Tags are permanent: the `v*` tag ruleset blocks deleting or moving them, and QMM's self-update trusts them. **Only
Jerzy starts a release.** Everything before the tag can be repeated as often as needed.

## Versions

- The first public release is `1.0.0`, QMM's first major release (Jerzy, 2026-11-30). Its candidates are
  `v1.0.0-rc.N`; there is no `0.x` series.
- A release candidate is a SemVer pre-release of the coming version: `v1.0.0-rc.1`, `v1.0.0-rc.2`, ... SemVer orders
  them `1.0.0-rc.1 < 1.0.0-rc.2 < 1.0.0`, and identifiers compare numerically, so `rc.10` comes after `rc.9`.
- The stable release is the same version without the suffix: `v1.0.0`. It is built again from its own tag; nothing is
  "promoted" from the RC.
- `release.yml` publishes a tag with a `-` as a GitHub **pre-release** with the same assets as a stable release.

## Who is offered what

| Running copy | "Include QMM pre-releases" | Offered |
| --- | --- | --- |
| Stable (`1.0.0`) | off (default) | newer stable releases only; never an RC |
| Stable | on | the newest release, RC or stable |
| RC (`1.0.0-rc.1`) | either | the newest release, RC or stable: a pre-release copy always counts pre-releases, so testers get `rc.2` without changing the setting, and `1.0.0` once it is out |

- Velopack never downgrades: an RC tester who turns the setting off stays on the RC until a newer stable exists.
- While only pre-releases are published, a stable copy with the setting off finds nothing to offer. That is "up to
  date", not an error (GitHub answers 404 for `/releases/latest`).
- The check needs no GitHub account. Without a stored token it is anonymous (GitHub allows 60 requests an hour per IP
  address, and QMM makes one per start or menu check), and a manual copy re-asks with the cached `ETag`. A used-up
  limit is a failed check: a status-bar note at startup, an error dialog from the menu.

## RC checklist

1. **Freeze:** everything for the release is merged to `main`, CI is green on `main`, and the nightly run (Live, E2E,
   Docker, packages) is green or its failures are understood (no open "Nightly run failed" issue).
2. **Readiness:** run `/release-check 1.0.0-rc.1` (`.claude/commands/release-check.md`): clean `main`, unused tag,
   Definition of done, `--version` prints the version, asset names match the spec.
3. **Dry run (optional):** run the full suite by hand (Actions → Full suite → Run workflow, on `main`); last night's
   run did the same if `main` hasn't changed since. It builds, packs, smoke-tests and verifies every asset with
   version `0.0.1-dryrun.<n>` and creates no release. Its package tests (`packages.yml`) install `Setup.exe` silently, start it, self-update it to a second build through "Update
   now", and uninstall it (keeping `%LocalAppData%\QMM`); on Linux they start the AppImage with and without FUSE,
   self-update it the same way, and start the tar.gz. Download the artifacts if you want to try the installers.
4. **Release (Jerzy):** Actions → Release → Run workflow, branch `main`, version `1.0.0-rc.1` (without the `v`). No
   git commands are needed. The run checks that the version is SemVer and its tag is unused, runs the full suite on
   the `main` commit (Live, E2E on both systems, Docker), then builds the assets with that version and runs their
   package tests (install, start, self-update to a local higher build, uninstall, distros), and only then creates the
   release with generated notes, creating the tag `v1.0.0-rc.1` on the tested commit. Nothing is tagged if a check
   fails, so a failed run can simply be run again. A version with a `-` becomes a pre-release, one without it a
   stable release. Expect 20 to 40 minutes, mostly the E2E jobs. Pushing the tag from a clone
   (`git tag v1.0.0-rc.1 origin/main && git push origin v1.0.0-rc.1`) starts the same workflow.
5. **Post-release verification** runs by itself after that (`post-release.yml`): it downloads the published files,
   checks their checksums, installs and starts them on both systems, and checks that the previous release's installed
   copy is offered this one by the real GitHub. A failure opens an issue "Release <tag> failed post-release
   verification"; the fix is the next RC. Run it again by hand under Actions → Post-release verification.
6. **Check the release page:** marked "Pre-release", 15 assets plus `SHA256SUMS.txt`, notes readable.
7. **Smoke by hand:** CI already installed, started and uninstalled every package of this tag (steps 4 and 5). By
   hand, only look at what CI can't see: Windows SmartScreen's prompt on the downloaded `Setup.exe`, the Start menu entry and
   icon on a real desktop, the AppImage on a real Linux desktop (Wayland, HiDPI), and Help → About shows
   `1.0.0-rc.1`.
8. **Self-update test (spec acceptance test 19) on RCs** instead of burning `v1.0.0` / `v1.0.1`. The package tests
   prove the mechanics with a local feed and post-release verification proves the real feed offers the update; this
   step proves the whole user experience on a real desktop:
   1. Install `rc.1` with the Velopack installer (Windows) and the AppImage (Linux); change a setting so you can see
      it survive.
   2. Release `1.0.0-rc.2` from `main` (Jerzy, Actions → Release → Run workflow), after a real fix or a harmless change merged since `rc.1`.
   3. Start the `rc.1` install: the prompt offers `1.0.0-rc.2`; "Update now" shows progress, QMM closes and comes back
      as `rc.2`, shows "Updated to 1.0.0-rc.2", and the setting is unchanged.
   4. Start the plain-archive `rc.1`: the prompt appears with the manual-copy note, and "Update now" opens the
      `rc.2` release page without changing any file.
   5. "Later" goes on to the mod update check, and Help → Check for QMM updates offers it again (test 20).
   6. Record the result in the F22 report (`claude-working-directory/reports/122-self-update.md`).
9. **Feedback:** fixes go to `main` as usual; each round is a new `rc.N`.

## Stable release

1. The last RC passed the checklist and nothing but release notes changed since (otherwise make another RC).
2. `/release-check 1.0.0`, then Jerzy runs Actions → Release → Run workflow with version `1.0.0`.
3. RC installs are offered `1.0.0` automatically (it is newer than any `1.0.0-rc.N`). Stable installs only ever see
   stable releases from now on.

## Nightly and weekly runs: the external scheduler

GitHub's own cron is not used, because its runs started hours late or not at all (ADR 0012). An external scheduler
(cron-job.org) starts both workflows through the API with `scheduled: true`; their runs show up as "Nightly (scheduled)"
and "Weekly health (scheduled)".

1. **Token:** GitHub → Settings → Developer settings → Fine-grained tokens → Generate new token. Repository access:
   only this repository. Permissions: Actions, read and write (Metadata read-only is added by itself). Expiration: the
   longest offered. Keep it only in the scheduler.
2. **Jobs** on cron-job.org (time zone UTC; off the full hour, when GitHub is busiest):

   | Job | Schedule | URL |
   | --- | --- | --- |
   | Nightly | every day, 02:17 | `https://api.github.com/repos/Yuri1986/Quasimorph-Mod-Manager/actions/workflows/nightly.yml/dispatches` |
   | Weekly health | Mondays, 04:23 | `https://api.github.com/repos/Yuri1986/Quasimorph-Mod-Manager/actions/workflows/health.yml/dispatches` |

   Both: method `POST`; headers `Accept: application/vnd.github+json`, `Authorization: Bearer <token>`,
   `X-GitHub-Api-Version: 2022-11-28`, `Content-Type: application/json`; body
   `{"ref":"main","inputs":{"scheduled":"true"}}`. Turn on the e-mail notification for failed executions. GitHub
   answers a good call with 204 (or 200).
3. **Check:** "Test run" in cron-job.org starts a real run; it appears under Actions with "(scheduled)" in its name.
4. **When the token expires** the calls fail with 401 and cron-job.org e-mails you: generate a new token and paste it
   into both jobs.

## Known gaps

- No delta packages yet: every update downloads the full package (spec, Release pipeline).
