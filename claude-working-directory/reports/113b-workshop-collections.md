# 113b — Workshop collections (F13b): report

2026-11-29

## Result

A Workshop collection ID or URL in Add by ID/URL (or passed to `IAddToQueueWorkflow.AddInputsAsync`, which F19's
toolbar will call) is expanded into its items before anything is queued. Each collection asks "Add missing only" /
"Add all" / "Cancel", showing how many of its items are already installed. Spec acceptance test 14 is covered by
`WhenAddingCollection/ForChoice`.

## What changed

- `IWorkshopApiClient.GetCollectionsAsync` (batched `GetCollectionDetails`); `GetCollectionChildrenAsync` delegates.
- Core `Queue/`: `IWorkshopCollectionExpander`, `WorkshopCollectionExpander`, `WorkshopCollection`,
  `WorkshopCollectionExpansion`; registered in `AddQmmQueue()`.
- App `AddToQueueWorkflow`: expansion, installed-ID scan (only when a collection was found), the question, nested
  collections in the "not added" list, notices for a cancelled or fully installed collection.
- Add by ID/URL dialog text mentions collection URLs.
- Spec "Download queue" → Collections describes the behaviour.

## Checks

In the .NET 10 SDK container (Linux): build 0 warnings, `dotnet format --verify-no-changes --severity info` clean,
default tests 1096 passed, 4 skipped. The one failure is the Playwright web-script test, whose Chromium isn't installed
in this container (unrelated; CI installs it).

## Open points

- The question names the collection by ID, not by title: the title needs one more details call. Cheap to add if the maintainer
  wants it (one batched `GetPublishedFileDetails` for the collection IDs).
- Collections of another game: the collection itself isn't app-checked, but each child is, so its items are rejected as
  "isn't a Quasimorph item".
- Real `GetCollectionDetails` answers for a non-collection item in a batch are still only checked by the nightly Live
  test (the cloud proxy blocks api.steampowered.com).
