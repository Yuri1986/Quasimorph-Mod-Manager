# 113 — Download queue and Add by ID/URL (F13a): report

2026-11-29

## Result

Mods → Add by ID/URL and Mods → Download queue work end to end for Workshop items: the IDs or URLs are classified,
checked with Steam, saved in `<AppData>/queue.json`, shown in a panel next to the library, downloaded with one SteamCMD
call and installed through the F10 install path. Collections (F13b) are not in this change; the seam is in
`AddToQueueWorkflow`, before the items are resolved.

## What was built

- Core `Queue/`: `IModInputClassifier` (IDs, Workshop item URLs with or without scheme/`www.`, GitHub repository,
  releases and tag URLs kept for F17), `IDownloadQueue` (singleton, `queue.json`, duplicates reported, corrupt file
  moved aside, newer file left alone), `IWorkshopQueueCandidateResolver`, `IQueueStatusResolver` (badges),
  `IDownloadQueueRunner`. Registered by `AddQmmQueue()`.
- Core `Workshop/`: `WorkshopItemSource : IModSource` and its factory (`"<id> <title>"`, `"<id>"` fallback and the
  "ID only" setting, `" (2)"` numbering, adopts `^<id>( |$)` and manual folders by UniqueModName, deletes SteamCMD's
  copy only inside the SteamCMD folder).
- App `Queue/`: `DownloadQueueViewModel` (panel, singleton), `AddByIdViewModel` (live list of rejected lines),
  `AddToQueueWorkflow` (guard `AddFromWorkshop`), `DownloadQueueWorkflow` (guard `DownloadQueue`, tracker, summary).
  Registered by `AddQmmAppQueue()`. Main window is 1200 px wide by default so the library keeps its columns next to
  the 260 px queue panel; the two Linux goldens were re-rendered (rendering on this host matches CI's goldens on main).

## Decisions worth a look

- The queue entry reuses the polymorphic `ModSource` of `state.json`, so F17 adds `github` entries without a new format.
- "Download queue" stays clickable with an empty queue, so acceptance test 4 (guard dialog) works without queued items.
- The runner reads the details again before downloading, so the recorded baseline comes from the same answer as the
  check (install path step 6). If that call fails the mods still install, into `"<id>"` folders, with an unknown baseline.
- A cancelled duplicate check keeps the entry queued (not Failed) and deletes the download.
- Spec test 6 needs the real install's situation: a `"3469678797 Mod Configuration Menu"` folder plus a manual `MCM`.
  With only `MCM`, step 3.2 adopts it and no duplicate check fires (covered by a test of its own).
- Until F17, the classifier puts "GitHub mods aren't supported yet" in a GitHub line's reason; F17 removes it.

## Tests

1,094 default tests on Linux (host, xvfb): 1,091 passed, 3 skipped (pre-existing Windows-only), 0 failed. New: 93 unit
(classifier, queue store, resolver, badges, Workshop source naming and clean-up, runner with the real install pipeline
including spec tests 5 and 6, workflows, dialog and panel view models), 1 integration (runner and `queue.json` on a real
temp folder), 3 headless UI (panel badges, empty state, Add by ID dialog). `dotnet format --severity info` leaves no diff.

## Not verified here

- A real SteamCMD download and the in-game part of spec test 5 (needs Jerzy's machine or the nightly Live job; no Live
  test was added because SteamCMD's CDN is blocked in this container).
- Windows and macOS goldens don't exist yet, as before; CI runs those layers there.
