# 113 — Download queue and Add by ID/URL (F13a): plan

2026-11-29

## Split (maintainer, 2026-11-29)

F13 is split in two:

- **F13a (this plan):** the input classifier, the persistent queue (`queue.json`) and its panel, the Workshop
  `IModSource` (F12 details → F11 download → F10 install), and the Add by ID/URL dialog. Spec tests 5 and 6.
- **F13b:** collection expansion ("Add all" / "Add missing only", spec test 14). It plugs into the seam described
  under "Collections" below, without changing the classifier, the queue or the runner.

## Design

Core, `Queue/`:
- `IModInputClassifier.Classify(text)`: splits on newlines and commas, trims, skips empty parts, and returns one
  `ClassifiedInput` per part: a Workshop ID (plain number or a `steamcommunity.com/sharedfiles|workshop/filedetails/?id=`
  URL, with or without `https://` and `www.`), a GitHub repository (`github.com/<owner>/<repo>`, `/releases`,
  `/releases/tag/<tag>`, kept as a `GitHubRepositoryReference` for F17), or a rejection with a reason.
- `QueueEntry(Source, Title, TimeUpdated, AddedAt, Error)` reuses the polymorphic `ModSource` of `state.json`
  (`workshop` now, `github` in F17). `QueueEntry.Key` identifies an item (`workshop:<id>`).
- `IDownloadQueue` (singleton, owns a lock): `LoadAsync`, `Entries`, `Changed`, `AddAsync` (duplicates are reported,
  not added), `RemoveAsync`, `ClearAsync`, `MarkFailedAsync`, `CompleteAsync` (installed entries leave). Persisted
  through `IJsonFileStore<QueueDocument>` to `<AppData>/queue.json`; a corrupt file is moved aside and the queue
  starts empty; a file from a newer QMM is left alone and the queue is not saved this run. Save failures are logged
  and the change is kept in memory.
- `IWorkshopQueueCandidateResolver.ResolveAsync(ids)`: one batched `GetPublishedFileDetails`; OK → a candidate with
  title and `time_updated`; unavailable / wrong app → rejected with a reason; a failed API call → candidates without a
  title (still queued; the title is shown as "Workshop item <id>").
- `IDownloadQueueRunner.RunAsync(progress, ct)`: the Workshop entries, a fresh details call (title and the
  `time_updated` recorded as the baseline, install path step 6), one batched SteamCMD call, then `IModInstaller` per
  item. Installed → `CompleteAsync`; failed → `MarkFailedAsync` with the reason; cancelled duplicate check → stays
  queued. SteamCMD's copy is deleted by the source after state is written (step 9), and also after a failure.

Core, `Workshop/`:
- `WorkshopItemSource : IModSource`, created by `IWorkshopModSourceFactory`: tracked by Workshop ID, adopts
  `^<id>( |$)` folders and manual folders with the same UniqueModName, new folder `"<id> <title>"` (sanitized,
  60 text elements) or `"<id>"` (empty title, failed API call, or the "ID only" naming setting), numbered `" (2)"`.
  Clean-up deletes the downloaded folder only when it lies inside the configured SteamCMD folder (Rule 4).

App, `Queue/`:
- `DownloadQueueViewModel` (singleton): the entries with badges (Queued / Installed / Update available / Failed),
  context-menu Remove, Clear, Download queue (guarded: `Operation.DownloadQueue`), double-click opens the item page
  in the system browser (until F19), and a short notice line (duplicates, rejected lines, results).
  Installed / Update available come from the library rows (Workshop ID; update when the installed baseline is older
  than the entry's `time_updated`).
- `AddByIdViewModel` dialog: a multi-line box with a live list of rejected lines; "Add" while at least one line is
  usable.
- `IAddToQueueWorkflow`: guard (`Operation.AddFromWorkshop`) → classify → resolve → add → notice.
- `IDownloadQueueWorkflow`: guard → tracker → runner → summary dialog (failures, installer warnings such as missing
  dependencies) → library refresh.
- Mods → Add by ID/URL opens the dialog; Mods → Download queue runs the queue. The panel sits under the library.

## Collections (F13b seam)

The classifier only knows "a Workshop ID"; whether it is a collection needs Steam. F13b adds the expansion inside
`IAddToQueueWorkflow`, before `IWorkshopQueueCandidateResolver` (`GetCollectionChildren` → choice dialog → child IDs),
so the queue only ever holds items. Until then a collection ID is queued as an item and its download fails with
SteamCMD's message.

## Tests

Unit: classifier table; queue rules (duplicate, persist and reload, corrupt file, complete/fail); resolver; Workshop
source naming; runner with fake SteamCMD/API and the real install pipeline on a fake file system (spec test 5 folder,
`Order`, baseline, SteamCMD copy deleted; test 6 duplicate against manual `MCM`); view models (dialog, panel, menu).
Integration: the runner on a real temp folder. UI: the panel renders entries and badges; goldens updated.
