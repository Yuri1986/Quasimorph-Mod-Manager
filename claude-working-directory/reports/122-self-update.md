# 122 — QMM self-update (F22): report

2026-11-30 · plan: `plans/122-self-update.md` · ADR 0007 · spec "QMM self-update", "Startup sequence"

## What was built

- **Core:** `ISemanticVersionComparer` (SemVer 2.0 precedence), `GitHubRelease.Body`, `ISelfUpdateService` with
  `SelfUpdateOffer` / `SelfUpdateCheckResult` / `SelfUpdateOutcome`, and `NotifyOnlySelfUpdateService` (release client
  on `ProductInfo.UpdateRepository`; "Update now" opens the release page; no file-system dependency).
- **App:** `IVelopackUpdateManager` (thin adapter over `UpdateManager` + `GithubSource`, a new manager per call so the
  pre-release setting and token count at once), `VelopackSelfUpdateService` (no downgrades; download with progress
  and cancellation; `WaitExitThenApplyUpdates(restart: true)`), install-kind selection in `AddQmmAppSelfUpdate`,
  `SelfUpdateDialogViewModel` + view (versions, notes, manual-copy note, Update now / Later, progress + Cancel,
  errors stay in the dialog, Update now blocked live while another operation runs), `SelfUpdateWorkflow` (startup
  step 2 and Help → Check for QMM updates), and `UpdatedToNotice` fed by `VelopackApp.OnRestarted` in `Main`.
- The placeholder `NoStartupSelfUpdateCheck` and the Help menu's `UnavailableCommand` stub are gone; no menu stub is
  left.

## Decisions taken without asking (all reversible)

- **QMM shuts down normally to apply a Velopack update** (`WaitExitThenApplyUpdates` + `Shutdown()`) instead of
  `ApplyUpdatesAndRestart`, which calls `Environment.Exit` and would skip flushing the log and disposing the container.
- **The notify-only check reuses the GitHub release client**, so it sends the stored GitHub token (if any) and uses the
  `ETag` cache. The spec said "unauthenticated"; the token only raises the limit, and the cache keeps repeated starts
  from using it up. Spec updated.
- **"Updated to <version>" is a message dialog** shown between startup steps 1 and 2, regardless of the startup
  switches, because the user explicitly asked for the update in the previous run.
- **Release notes are shown as plain text** (selectable), not rendered Markdown: no Markdown renderer is in the
  dependency set, and adding one for this dialog isn't worth it yet.
- **Velopack re-checks the feed on "Update now"** rather than keeping the check's `UpdateInfo`, so the service stays
  stateless and the download always targets what the feed offers now.

## Tests

- Unit (49 new): version precedence and non-versions; notify-only check (newer, same/older, pre-release switch,
  empty notes, rate limit, bad tag) and update (opens only the page, no file dependency, browser failure); Velopack
  check (offer, none, downgrade, pre-release switch, network error, rate limit) and update (progress then apply,
  cancel, failure, no longer offered); workflow startup (quiet note, note removal, Later, restart shuts down, manual
  copy goes on, pre-release setting) and menu (latest-version message, error dialog, offered again after Later,
  runs as an operation, race with a starting operation); dialog (blocked tooltip, unblocked when the operation ends,
  progress, Cancel, failure, closing cancels); "Updated to" notice; install kind through the container; Help menu.
- Headless UI (1): the prompt shows the versions, notes and manual-copy note, Update now is disabled while an install
  runs, and Later closes it.
- Updated: startup sequence order (notice before step 2), menu stub counts.
- Local run in the .NET 10 SDK container: build with zero warnings, `dotnet format --verify-no-changes --severity info`
  clean, Unit 1421 / UI 55 / Integration 60 passed.

## Open

- **Acceptance test 19 (manual)** needs two real releases (`v0.1.0`, `v0.1.1`) on the public repository. Tags are
  permanent under the `v*` ruleset, so this waits for the maintainer's go-ahead. Steps: tag `v0.1.0`, install it with
  `QuasimorphModManager-win-x64-Setup.exe` (and the Linux AppImage), tag `v0.1.1`, start 0.1.0, accept the prompt:
  expect the download progress, a restart as 0.1.1, "Updated to 0.1.1", and unchanged settings. Then run the plain
  `QMM-0.1.0-win-x64.zip`: the prompt appears with the manual-copy note and "Update now" opens the release page.
- Acceptance test 20 is covered by unit tests (Later goes on to the mod check; the menu offers it again).
- Not covered by automated tests: `VelopackUpdateManager` itself (it only forwards to Velopack, which F28's spike
  proved on both RIDs).

## Follow-up (2026-11-30, after merge): release candidates and users without GitHub

The maintainer asked for an RC1 process and about users without GitHub.

- `docs/releasing.md`: versions, who is offered what, the RC checklist (dry run, tag, checks, acceptance test 19 on
  `rc.1` → `rc.2` instead of burning `v0.1.0` / `v0.1.1`), the stable release, known gaps.
- A pre-release copy always counts pre-releases (testers get the next RC with the setting off); stable copies with
  the setting off never see an RC.
- Notify-only: GitHub's 404 (no eligible release yet, for example only pre-releases) is "up to date", not a failed
  check. Before, a stable copy would show "Couldn't check for QMM updates" at every start until the first stable
  release.
- Users without GitHub: the token was always optional. New tests run the notify-only check through the real release
  client with no token: no `Authorization` header, the cached `ETag` is sent on the next start, and a used-up
  anonymous limit is a failed check.

## Follow-up (2026-11-30): release notes for Velopack copies

The maintainer approved closing the gap: `VelopackSelfUpdateService` now reads the notes from the GitHub release of tag
`v<version>` (through `IGitHubReleaseClient`, cached with its `ETag`) when the package has none, which is always the
case with today's `release.yml`. A failed request leaves the offer without notes; it never fails the check.
