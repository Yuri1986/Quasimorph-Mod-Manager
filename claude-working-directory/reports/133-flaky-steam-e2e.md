# 133 — Flaky Windows Steam E2E scenarios

Date: 2026-12-05. Scope: the Windows E2E job of `e2e.yml` (full suite on PR #62 and PR #64), where each run passed
38 of 39 scenarios and a different live-Steam scenario failed each time.

## Failures looked at

| Run / job | Scenario | Symptom |
| --- | --- | --- |
| 47558401197 (PR #62), job 145793930141 | `WhenBrowsingInWebView2.ShouldRunThePageScript` | Waited 60 s for `Queue.Entry.3754620214` |
| 47573058478 (PR #64) attempt 1, job 145840070523 | `WhenAWorkshopModIsOutdated.ShouldOfferAndInstallTheUpdate` | 2 folders for the Workshop ID after the update |
| 47573058478 (PR #64) attempt 2, job 145843506872 | `WhenBrowsingInWebView2.ShouldRunThePageScript` | Waited 60 s for `Queue.Entry.3754620214` |

The other failed Windows E2E jobs on PR #64 (runs 47569586139, 47571348339, 47572234340) were the `.7z` drag-and-drop
attempts that PR #64 itself replaced, and the scheduled Nightly of 2026-12-05 11:37 UTC ran before the E2E rewrite
(PRs #57–#61). Neither is a flake of the current suite.

## Root causes

### 1. Workshop update: the test asserted in the middle of the safe swap

`ModFolderSwapper.SwapAsync` copies the new version to `<folder>.qmm-tmp`, renames the old folder to
`<folder>.qmm-old`, renames the copy into place, copies the user's config-like files back, and only then sends
`.qmm-old` to the system trash. `ModInstaller` records the new `timeUpdated` in `state.json` after the swap returns.

The test waited only until the folder held files other than `modmanifest.json` and `config.txt`, which is true right
after the copy is renamed into place. It then counted `<id>*` folders while `.qmm-old` was still waiting for the
Recycle Bin (a shell call that can take a moment on a runner), and found two. The `config.txt` check right before it
raced the same way (the file is copied back after the rename) and only passed by luck.

Fix: wait until the folder has the mod's files **and** `state.json` no longer holds the old version, which the
installer writes after the swap has finished, then assert. The assertions themselves are unchanged. QMM itself was
right.

### 2. WebView2 flow: QMM dropped a page's second Add while the first was still running

Both WebView2 failures have the same shape in QMM's log: the first tile (3850543481) is queued, the required-items
check fetches its Workshop page (about 0.7 s), and then nothing — the second badge's Add (3754620214) never reaches the
queue.

`WorkshopBrowserViewModel.AddItemAsync` returned at once when `IsBusy` was set. The queue entry appears as soon as the
item is queued, before the required-items check ends, so the test (which waited for the first entry before clicking the
second badge) clicked during that window and the second Add was silently lost. A user who clicks two tiles' Add within
a second hits the same bug: the second badge stays "Add" and nothing says why.

Fix (product): Adds from the page and the toolbar now run one at a time in the order they came, through a task chain
on the UI thread; an Add that arrives while another runs waits its turn and is logged. `IsBusy` stays true until the
last waiting Add finishes, so the toolbar's Add to queue stays disabled meanwhile. Spec "In-page badges" says so. Unit
test `ForPageMessages.ASecondAddBadge_WhileTheFirstIsRunning_WaitsItsTurn_InsteadOfBeingLost` fails without the fix.

Fix (test): the start page's tiles are Steam's weekly most popular items, so a tile may need other Workshop items. Its
"Required items" question would then hold the next Add (now correctly waiting) and the detail page's Add to queue. The
flow answers "Not now" whenever that question is open; Required items keep their own scenario
(`WhenAddingAModWithRequiredItems`).

### 3. The same race in other scenarios that read QMM's files

PR #65's first full-suite run failed `WhenTheReleaseHasSeveralArchives.ShouldAskOnceAndRememberTheChoice` (fake GitHub,
no Steam) with `FileNotFoundException` for `state.json`: it waited for the mod's `version.txt`, then read `state.json`
at once, before the installer had written it. Waits that read `version.txt` during an update can also hit the moment
the mod's folder is renamed to `.qmm-old`.

Fix: `FakeGameInstall.StateContains` and `TryReadModFile` return "not yet" while a file is missing or being written,
and the scenarios wait on them (asset choice, GitHub update, Sync all unknown, Workshop update). Scenarios that read
`state.json` only after a later step (the queue entry leaving, `Order` appended) already see the finished install.

## Not changed

- No retry was added for live-Steam scenarios.
- The runner's console window (Windows Terminal) covers part of QMM in the screenshots. Neither failure depended on it:
  Playwright clicks the page over CDP and the update flow only reads files. It stays as it is.
- SteamCMD "Failure"/"Busy" on Linux (PR #61) was already handled by clearing `steamapps/workshop` per scenario and did
  not recur in these runs.
