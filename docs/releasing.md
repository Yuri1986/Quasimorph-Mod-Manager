# Releasing QMM

How releases are made: developer builds automatically, release candidates (RC) and stable releases by hand. The
pipeline itself is in `docs/spec.md`, "Release pipeline" (`.github/workflows/release.yml`, `nightly.yml`); the
decisions are ADR 0013; this page is the checklist around them.

Stable tags are permanent: the `v*` tag ruleset blocks deleting or moving them, and QMM's self-update trusts them.
Release candidate and developer build tags are deleted with their releases once the stable release is out, so the
ruleset excludes them (one-time setup below). **Only the maintainer starts a release candidate or a stable release.**
Everything before the tag can be repeated as often as needed.

## Versions

| Kind | Tag | Made | Meaning |
| --- | --- | --- | --- |
| Stable | `vX.Y.Z` | by hand (Actions → Release) | X: major changes, possibly incompatible with cooperating apps; Y: new or changed features, backward compatible; Z: fixes only, backward compatible |
| Release candidate | `vX.Y.Z-rc.N` | by hand (Actions → Release) | a candidate for `X.Y.Z`: stable enough to run, may still have bugs |
| Developer build | `vX.Y.Z-dev.N` | automatically, by the nightly run when the app in `main` changed and passed every test (`nightly.yml`) | the newest code towards `X.Y.Z`; may still have bugs |

- The first public release is `1.0.0`, QMM's first major release (maintainer, 2026-11-30); there is no `0.x` series.
- SemVer orders `1.0.0-dev.N < 1.0.0-rc.N < 1.0.0`, and identifiers compare numerically, so `rc.10` comes after `rc.9`.
- The stable release is built again from `main`; nothing is "promoted" from the RC.
- Release candidates and developer builds are GitHub **pre-releases** with the same files as a stable release. The
  Release workflow refuses any other suffix.
- **Nobody types `rc.N`** (maintainer, 2026-12-12). The Release workflow takes the version as `X.Y.Z` and the kind as a
  choice (`stable` or `rc`), and works out the number from the existing tags and releases
  (`scripts/ci/versions.sh next-release`): `rc` gives `X.Y.Z-rc.N` with `N` one above the highest RC of `X.Y.Z` (or
  `1`), `stable` gives `X.Y.Z`. It fails before any test runs when the stable release `X.Y.Z` already exists (its
  RCs are closed then) or when `X.Y.Z` is below the newest stable release. Developer builds come only from the
  nightly run.
  The run's "Version" job prints the computed version; the release title and tag show it too.
- **A developer build's version** is the version the next release is meant to have: the open RC's (an RC, or an
  earlier developer build, above the newest stable release; developer builds never go down), otherwise the newest stable release with the patch number + 1; `N` counts up. Nobody has to set anything after a
  release. A person picks the version only where it is a real choice, and then as a workflow input: a minor or major
  release starts with its first RC (Release workflow, version `1.1.0`, kind `rc`), and the developer builds follow it. To
  get developer builds of `1.1.0` before that RC, run Actions → Nightly → Run workflow with `next_version` `1.1.0`
  (and `force_release` if the app hasn't changed since the newest release); the build it publishes carries `1.1.0`
  and later ones keep it. There is no repository variable to remember.

## History and clean-up

- Release candidates and developer builds stay published as history until the next stable release.
- The stable release's run deletes, after its post-release verification, the releases (with their files) and tags of
  every release candidate and developer build below it (`scripts/ci/prune-releases.sh`). Older stable releases stay.
- **One-time setup (maintainer):** Settings → Rules → Rulesets → the `v*` tag ruleset → Target tags → Exclude by pattern:
  `v*-*`. Stable tags stay protected; pre-release tags become deletable. Without it the workflow still deletes the
  releases, and warns about every tag it couldn't delete.

## Who is offered what

The setting **QMM update channel** (Settings → Updates) chooses which releases count as updates, whatever kind of
copy is running (maintainer, 2026-12-09). Each channel prefers some kinds and falls back to the others only while none of
the preferred kinds is published at all:

| Channel | Offered |
| --- | --- |
| Stable releases (default) | the newest stable release; without any stable release, the newest RC; without any RC either, the newest developer build |
| Release candidates | the newest stable release or RC; without either, the newest developer build |
| Developer builds | the newest release of any kind |

- "Newest" is the highest version by SemVer, and only a version above the running one is offered.
- SemVer puts `1.0.1-dev.9` below `1.0.1-rc.1` even when dev.9 was built later, so a Developer-channel copy that took
  the RC isn't offered the developer builds numbered below it (ADR 0013).
- Velopack never downgrades: a copy whose setting is narrowed stays on its version until a newer offered one exists.
- No offered release yet is "up to date", not an error.
- The check needs no GitHub account. Without a stored token it is anonymous (GitHub allows 60 requests an hour per IP
  address, and QMM makes one per start or menu check), and a manual copy re-asks with the cached `ETag`. A used-up
  limit is a failed check: a status-bar note at startup, an error dialog from the menu.

## Developer builds

Nothing to do: the nightly run makes them. When `main` has changes since its newest release, it runs the full suite
on `main`'s commit (Live, E2E on both systems, Docker). Only when what QMM ships changed since the newest published
release of any kind, developer build, RC or stable (`src/`, the build settings, `Directory.Packages.props` outside its
`Tests` group, `global.json`, the solution, the installer script or `packages.yml`; `scripts/ci/app-changed.sh`) does it build the files with the next developer
version and run all their package tests; changes to docs, Markdown, tests or CI alone are tested but publish
nothing. An RC or stable release counts like a developer build: when a developer build was tested during the day and
its fixes went out as an RC or stable release, the next night makes no developer build unless more app changes were
merged after that release (maintainer, 2026-12-11). Only if everything is green does it publish the pre-release `QMM X.Y.Z-dev.N (developer build)`
with its release notes (below), then checks that the previous developer build's installed copy is offered the new one. Several
merges in a day give one developer build. A red night publishes nothing and opens (or comments on) "Nightly run
failed"; the next green run closes it. For a developer build before the night: Actions → Nightly → Run workflow (on
`main`). To publish one although the app didn't change (for example to try the self-update), tick `force_release`.

## Release notes

Release notes are incremental per kind of release (maintainer, 2026-12-11; `scripts/ci/release-notes.sh`, used by
`release.yml` and `nightly.yml` instead of GitHub's `--generate-notes`, which compares with the newest older release
of any kind):

- A developer build lists what changed since the previous developer build of the same version, a release candidate
  since the previous release candidate of the same version, a stable release since the previous stable release.
- The first developer build or release candidate of a version (and every stable release) compares with the newest
  stable release below its version, so `1.1.0-rc.1` lists the changes since `1.0.0`. With no such stable release the
  notes list everything since the start of the project (`1.0.0-rc.1`).
- "What's Changed" lists only the pull requests that changed what QMM ships, by the same allowlist that decides
  whether the nightly run publishes a developer build (`scripts/ci/app-changed.sh`: `src/`, build settings, package
  versions except the tests' own, SDK pin, solution, installer script, `packages.yml`). Changes to tests, CI, docs and other infrastructure
  are left out of every kind of release. The base tag comes from `scripts/ci/versions.sh notes-base`.
- On top goes a "Summary" when the Release workflow's optional input **Release description** is filled. There is no
  summary written by AI: GitHub Models, the only free way to run one from Actions, was retired on 2026-07-30
  (maintainer, 2026-12-11: drop it if it can't be free).
- To fix a published release's notes: edit the release on GitHub (pencil icon) and paste the output of
  `scripts/ci/release-notes.sh <tag> <tag>` run with `GH_TOKEN` and `GITHUB_REPOSITORY` set.

## RC checklist

1. **Freeze:** everything for the release is merged to `main`, CI is green on `main`, and the nightly run (Live, E2E,
   Docker, packages) is green or its failures are understood (no open "Nightly run failed" issue).
2. **Readiness:** run `/release-check 1.0.0-rc.<N>` (the next RC; the newest one is on the Releases page) (`.claude/commands/release-check.md`): clean `main`, unused tag,
   Definition of done, `--version` prints the version, asset names match the spec.
3. **Dry run (optional):** run the full suite by hand (Actions → Full suite → Run workflow, on `main`); last night's
   run did the same on `main` as it was then (and published it as a developer build). It builds, packs, smoke-tests and verifies every asset with
   version `0.0.1-dryrun.<n>` and creates no release. Its package tests (`packages.yml`) install `Setup.exe` silently, start it, self-update it to a second build through "Update
   now", and uninstall it (keeping `%LOCALAPPDATA%\QuasimorphModManager`, then once more deleting it); on Linux they start the AppImage with and without FUSE,
   self-update it the same way, and start the tar.gz. Download the artifacts if you want to try the installers.
4. **Release (maintainer):** Actions → Release → Run workflow, branch `main`, version `1.0.0` (without the `v` or a
   suffix), kind `rc`, and optionally a Release description (see "Release notes"). No git commands are needed, and
   the RC number isn't typed: the run takes the next one (`1.0.0-rc.1`, then `rc.2`, ...; see "Versions"). It checks
   that `X.Y.Z` can still get an RC, runs the full suite on
   the `main` commit (Live, E2E on both systems, Docker), then builds the assets with the computed version and runs their
   package tests (install, start, self-update to a local higher build, uninstall, distros), and only then creates the
   release with its release notes (see "Release notes"), creating the tag (for example `v1.0.0-rc.1`) on the tested commit. Nothing is tagged if a check
   fails, so a failed run can simply be run again and gets the same number. One exception: the E2E flows that need the
   real Steam (`[Category("Steam")]`) don't block a release (maintainer, 2026-12-13), because a slow or unavailable Steam isn't
   a QMM bug. When only they fail, the release is published anyway, with a warning in the run and an issue "Release
   <tag>: E2E flows that need Steam failed". Run the full suite again; if they fail again, the cause isn't Steam. The
   nightly run stays strict. An `-rc.N` version becomes a pre-release, one without a suffix a
   stable release. Expect 20 to 40 minutes, mostly the E2E jobs. Pushing the tag from a clone
   (`git tag v1.0.0-rc.1 origin/main && git push origin v1.0.0-rc.1`) starts the same workflow.
5. **Post-release verification** runs by itself after that (`post-release.yml`): it downloads the published files,
   checks their checksums, installs and starts them on both systems, and checks that the previous release's installed
   copy is offered this one by the real GitHub (the previous release of the same kind). A failure opens an issue
   "Release <tag> failed post-release verification"; the fix is the next RC. Run it again by hand under Actions → Post-release verification.
   A warning that GitHub's anonymous rate limit was used up means an update check was skipped, not passed: re-run the
   job (Re-run failed jobs won't, as nothing failed; use Re-run all jobs).
6. **Check the release page:** marked "Pre-release", 8 files plus `SHA256SUMS.txt` (and GitHub's source archives),
   notes readable.
7. **Smoke by hand:** CI already installed, started and uninstalled every package of this tag (steps 4 and 5). By
   hand, only look at what CI can't see: Windows SmartScreen's prompt on the downloaded `Setup.exe`, the installer's pages (folder, shortcuts), the Start menu
   entry and icon on a real desktop, the uninstall's question about QMM's data, the AppImage on a real Linux desktop (Wayland, HiDPI), and Help → About shows
   `1.0.0-rc.1`.
8. **Self-update test (spec acceptance test 19) on RCs** instead of burning `v1.0.0` / `v1.0.1`. The package tests
   prove the mechanics with a local feed and post-release verification proves the real feed offers the update; this
   step proves the whole user experience on a real desktop:
   1. Install `rc.1` with the Velopack installer (Windows) and the AppImage (Linux); change a setting so you can see
      it survive.
   2. Release `1.0.0-rc.2` from `main` (maintainer, Actions → Release → Run workflow, version `1.0.0`, kind `rc`), after a real fix or a harmless change merged since `rc.1`.
   3. Start the `rc.1` install: the prompt offers `1.0.0-rc.2`; "Update now" shows progress, QMM closes and comes back
      as `rc.2`, shows "Updated to 1.0.0-rc.2", and the setting is unchanged.
   4. Start the Linux tar.gz `rc.1`: the prompt appears with the manual-copy note, and "Update now" opens the `rc.2`
      release page without changing any file.
   5. "Later" goes on to the mod update check, and Help → Check for QMM updates offers it again (test 20).
   6. Record the result in the F22 report (`claude-working-directory/reports/122-self-update.md`).
9. **Feedback:** fixes go to `main` as usual; each round is a new `rc.N`.

## Stable release

1. The last RC passed the checklist and nothing but release notes changed since (otherwise make another RC).
2. `/release-check 1.0.0`, then the maintainer runs Actions → Release → Run workflow with version `1.0.0` and kind `stable`.
3. RC and developer build installs are offered `1.0.0` automatically (it is newer than any `1.0.0-rc.N` or
   `1.0.0-dev.N`). From then on the Stable channel offers only stable releases.
4. After its post-release verification the run deletes every `1.0.0-rc.N` and `1.0.0-dev.N` release and tag (History
   and clean-up). The next nightly run after an app change publishes `1.0.1-dev.1` (or a manual run's `next_version`, if that is
   higher).

## Nightly and health runs: the external scheduler

GitHub's own cron is not used, because its runs started hours late or not at all (ADR 0012). A small self-hosted
dispatcher (ADR 0017) starts both workflows every day through the API with `scheduled: true`; their runs show up as
"Nightly (scheduled)" and "Health (scheduled)". It is one container (`curlimages/curl` with BusyBox `crond`) deployed
as a Docker Swarm stack on any always-on Linux machine that can reach `api.github.com`, for example a Raspberry Pi
(the image is multi-arch). It needs no inbound port and no other service.

| Run | Cron (UTC) | Workflow |
| --- | --- | --- |
| Nightly | `20 2 * * *` | `nightly.yml` |
| Health | `30 5 * * *` | `health.yml` |

Both are off the full hour, when GitHub is busiest. `crond` reads the cron in the container's time zone, which is UTC
because the stack sets no `TZ`. Keep it that way: with a local `TZ` the runs shift by an hour at each daylight-saving
change, and a run in the skipped or repeated hour can be missed or doubled.

1. **Token:** GitHub → Settings → Developer settings → Fine-grained tokens → Generate new token. Repository access:
   only this repository. Permissions: Actions, read and write (Metadata read-only is added by itself). Expiration: the
   longest offered. Store it only as the Swarm secret, never in the stack file:
   `printf '%s' '<token>' | docker secret create qmm_github_dispatch_token -` (Portainer: Secrets → Add secret).
2. **Stack:** deploy the file below as a stack (`docker stack deploy -c compose.yaml qmm-ci`, or Portainer: Stacks →
   Add stack → Web editor). Each call is a `POST` to
   `https://api.github.com/repos/Yuri1986/Quasimorph-Mod-Manager/actions/workflows/<workflow>/dispatches` with the body
   `{"ref":"main","inputs":{"scheduled":"true"}}`; GitHub answers a good call with 204 (or 200). `$$` is how a stack
   file writes a literal `$`. To change a time, edit `NIGHTLY_CRON` or `HEALTH_CRON` and redeploy the stack.

   ```yaml
   # QMM CI dispatcher: starts the Nightly and Health workflows every day through GitHub's
   # workflow_dispatch API (ADR 0012). Swarm stack for Portainer. The token is the Swarm secret
   # qmm_github_dispatch_token (fine-grained PAT: this repository only, Actions read and write).
   # Times are UTC (the image sets no TZ). Every call is logged to the container log.
   version: "3.8"

   services:
     dispatcher:
       image: curlimages/curl:8.23.0
       user: root                      # busybox crond needs root
       secrets:
         - qmm_github_dispatch_token
       environment:
         REPO: Yuri1986/Quasimorph-Mod-Manager
         NIGHTLY_CRON: "20 2 * * *"
         HEALTH_CRON: "30 5 * * *"
       entrypoint: ["/bin/sh", "-c"]
       command:
         - |
           cat > /usr/local/bin/dispatch <<'SCRIPT'
           #!/bin/sh
           # dispatch <workflow file>: one workflow_dispatch call, result in the container log.
           wf="$$1"
           code=$$(curl -sS -o /tmp/response -w '%{http_code}' --max-time 30 \
             --retry 3 --retry-delay 60 --retry-all-errors \
             -X POST \
             -H "Accept: application/vnd.github+json" \
             -H "Content-Type: application/json" \
             -H "X-GitHub-Api-Version: 2022-11-28" \
             -H "Authorization: Bearer $$(cat /run/secrets/qmm_github_dispatch_token)" \
             -d '{"ref":"main","inputs":{"scheduled":"true"}}' \
             "https://api.github.com/repos/$$REPO/actions/workflows/$$wf/dispatches")
           now=$$(date -u +%Y-%m-%dT%H:%M:%SZ)
           case "$$code" in
             200|204) echo "$$now $$wf: dispatched (HTTP $$code)" ;;
             *) echo "$$now $$wf: FAILED (HTTP $$code) $$(cat /tmp/response 2>/dev/null)"; exit 1 ;;
           esac
           SCRIPT
           chmod +x /usr/local/bin/dispatch
           mkdir -p /etc/crontabs
           {
             echo "REPO=$$REPO"
             echo "$$NIGHTLY_CRON dispatch nightly.yml > /proc/1/fd/1 2>&1"
             echo "$$HEALTH_CRON dispatch health.yml > /proc/1/fd/1 2>&1"
           } > /etc/crontabs/root
           echo "Schedules (UTC):"
           cat /etc/crontabs/root
           exec crond -f -l 8
       deploy:
         replicas: 1
         restart_policy:
           condition: any
         resources:
           limits:
             memory: 32M

   secrets:
     qmm_github_dispatch_token:
       external: true
   ```

3. **Check:** the container log starts with the schedules it installed, and every call adds one line,
   `<time> nightly.yml: dispatched (HTTP 204)` or `... FAILED (HTTP <code>) <GitHub's answer>`. A failed call is
   retried 3 times, a minute apart. To test without waiting, run `dispatch health.yml` inside the container
   (`docker exec`, or Portainer's console): it starts a real run, which appears under Actions with "(scheduled)" in its
   name.
4. **When the token expires** the calls fail with 401: create a new token, then replace the secret. A Swarm secret
   can't be updated in place, so remove the stack, `docker secret rm qmm_github_dispatch_token`, create it again with
   the new token, and redeploy.
5. **Missed runs:** `crond` doesn't catch up on a run whose time passed while the machine was off or the container was
   restarting; nothing on the dispatcher reports that.
6. **Watchdog:** `watchdog.yml` checks every 6 hours and after every push to main. When either workflow has had no
   scheduled run for 48 hours it opens the issue "Nightly (scheduled): no run for 48 hours" or "Health (scheduled):
   no run for 48 hours", and closes it once a scheduled run starts again. The issue lists what each HTTP status in the
   scheduler's log means. This is what notices a dispatcher that is down, offline or missing runs.

## What the scheduled runs test

Nightly tests `main` and publishes it as the next developer build when everything passes (above), so the **newest
published release of any kind** (stable, RC or developer build; `scripts/ci/latest-release.sh`) is always one it, or
the Release workflow, tested in full. A scheduled run runs the full suite every night, also when `main` hasn't changed,
because the Live, E2E and package tests depend on Steam, SteamCMD and GitHub, which change on their own. Health checks that
newest release's packages (vulnerabilities, licences) and its Workshop script against Steam; the link check runs on
`main`. Before the first release they test `main`.

CodeQL has two homes (ADR 0023). `codeql.yml` scans every pull request, every push to `main`, and `main` once a day. Health
scans the tag of the newest stable release or release candidate (its own category; in the Security tab, filter code
scanning by that tag), and its "CodeQL fixes not yet released" check fails while an alert is open in that release but
no longer on `main`, so a fix that hasn't shipped yet stays visible until the next release candidate or stable release.
Developer builds are left out of this comparison, because Nightly publishes one of every new `main` before Health runs,
so it would nearly always be a commit already scanned. The release scan is skipped when there is no such release yet or
its tag is the commit being tested.

## Known gaps

- No delta packages yet: every update downloads the full package (spec, Release pipeline).
