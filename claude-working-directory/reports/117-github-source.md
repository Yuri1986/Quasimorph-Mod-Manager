# F17 — GitHub source (report)

Plan: `plans/117-github-source.md`. Test repository for spec test 25: `NBKRedSpy/QM_SortToTabs` (maintainer, 2026-11-29).

## What was built

- **Core `GitHub/`:** release client (latest / pre-release list / pinned tag, drafts skipped, `ETag` + body cache in
  `<AppData>/github-cache.json`, `If-None-Match`, 403-with-0-remaining and 429 → "GitHub rate limit reached, try again
  after HH:mm", 404, 401), asset selector (archives only, version → `*` pattern, matching, remembered `:zipball`),
  downloader (redirects followed, 2 GB cap, partial file deleted, token only to `api.github.com`), queue candidate
  resolver (asset chosen once at add time, `pinned` for release URLs), queue runner (pattern → ask again only on 0 or
  several matches → download → F16 preparer → mod picker → F10 installer; staging deleted in every case; zipball
  without manifest → "needs building" text), token store (also the real `IGitHubTokenStatus`).
- **Core `Secrets/`:** `ISecretStore`; **Platform:** `WindowsSecretStore` (DPAPI, current user, `.dpapi` file),
  `LinuxSecretStore` (`0600` file written via a `0600` temp file, `0700` folder).
- **Shared models:** `GitHubModSource.Pinned` (default false), `QueueEntry.AssetName` (optional). The classifier no
  longer rejects GitHub URLs; the queue status resolver matches GitHub entries by owner/repo (update = newer
  `publishedAt` and another tag).
- **App:** asset picker dialog, zipball confirmation, `DialogGitHubChoices` (reuses F16's mod picker); Add by ID/URL
  queues GitHub lines; Download queue runs GitHub entries after Workshop ones, behind the trust notice, with the
  Install guard when the queue has only GitHub entries; queue rows show the Octicons GitHub mark (MIT),
  `owner/repo · tag · asset`; "Open page" opens the release page in the system browser (Workshop items keep F19's
  in-app browser). Settings window: masked box with "Set token" / "Clear token" (act at once).

## Decisions (confirmed by the maintainer, 2026-11-30: keep all as recommended)

1. **Asset chosen at add time**, not at download time, so the queue row can show the asset name and the question is
   asked once. The runner asks again only when the pattern stops matching exactly one file.
2. **Token buttons act immediately** rather than on Save: the token never goes through `settings.json`, and the
   Settings form's change tracking is built around it. Cancel doesn't undo a token change (spec says so).
3. **Guard after the Add dialog:** Add by ID/URL now guards on what was typed: `AddFromWorkshop` when any line is a
   Workshop item, otherwise the new `AddFromGitHub` (game + mods folders, no SteamCMD). A refusal therefore comes after
   typing, and the typed lines are lost. Running a GitHub-only queue uses the Install guard (no SteamCMD).
4. **Update folder reuse:** a single-mod release reuses the folder state records for the same repository; mod packs
   go by folder name (`GitHubReleaseModSource.IsOnlyModOfRelease`).
5. **`github-cache.json` and `secrets/`** added to the `<AppData>` layout (spec updated).
6. `System.Security.Cryptography.ProtectedData` 10.0.15 (MIT, Microsoft) added for DPAPI instead of hand-written
   P/Invoke, so no new SOLID exception.

## Tests

- Unit: 1,185 (was 1,097 before F19's merge), 0 failed. New: pattern derivation/matching, asset selection (incl.
  test 26), client (headers, token, ETag/304, rate limit, 404/401, prerelease, pinned/draft), resolver (tests 25, 26,
  27, 28), runner (tests 25, 27, 28, failures, packs, progress), status badges, token store, token row, asset
  picker, release mod source, queue panel rows/open page, workflows, container.
- Integration: 63 passed, 0 failed; new on-disk tests 25 (install + update into the same folder), 27, 28 and the
  download cap, with a hand-written recorded answer (the proxy blocks `api.github.com`); Linux `0600` store; Windows
  DPAPI store (runs on `windows-latest`).
- Live (nightly): `WhenCallingLiveGitHub/ForAcceptanceTestRepository` reads the real latest release of
  `NBKRedSpy/QM_SortToTabs` and checks it has exactly one installable archive. The fixture's asset name is a guess
  (`QM_SortToTabs.zip`); if the live test shows another name, update the fixture.
- UI (headless): 47 passed. Smoke not run locally (needs the published binary); CI runs it.
- `dotnet format --verify-no-changes --severity info`: clean. Build: 0 warnings.

## Not done here

- Update check, startup dialog and the "edit `publishedAt` back" half of test 25 (F18). `Pinned` and
  `IncludePrerelease` are recorded for F18 to use; there is no UI yet to turn pre-releases on per mod.
