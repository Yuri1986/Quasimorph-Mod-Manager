# 113b — Workshop collections (F13b): plan

2026-11-29

## Goal

Spec acceptance test 14: adding a collection ID or URL offers "Add all" / "Add missing only", and the queue only ever
holds items. F13a left the seam in `IAddToQueueWorkflow.AddInputsAsync`, before the items are resolved; the classifier,
the queue and the runner stay unchanged.

## Design

- **F12 client:** `IWorkshopApiClient.GetCollectionsAsync(ids)` asks `GetCollectionDetails` for many IDs, batched at
  `MaxBatchSize` and de-duplicated like `GetDetailsAsync`. `GetCollectionChildrenAsync(id)` now delegates to it. One
  call per add instead of one per ID matters when a user pastes dozens of IDs.
- **Core `Queue/`:** `IWorkshopCollectionExpander.ExpandAsync(ids)` → `WorkshopCollectionExpansion(ItemIds,
  Collections, Warning)`, with `WorkshopCollection(Id, ItemIds, NestedCollectionIds)`. Not-a-collection and unavailable
  IDs stay items, so `WorkshopQueueCandidateResolver` keeps giving the reason. A failed call treats every ID as an item
  and warns. Transient (no state).
- **App `AddToQueueWorkflow`:** expand → when there is a collection, one `ILibraryLoader` scan for the installed
  Workshop IDs → one question per collection (existing `MessageDialogViewModel`, kind Question, buttons
  "Add missing only" (default), "Add all", "Cancel") → resolve item IDs and chosen children together → queue. Nested
  collections are listed among the "not added" lines when their parent is added. No new view, no `IDialogService`
  change, so no shared dialog files are touched.

## Why "Add missing only" is the default button

Enter on the safer choice: "Add all" re-queues installed items, and downloading them reinstalls (and can update) mods
the user didn't mean to touch.

## Tests

- Unit: client batching (`WhenGettingCollections/ForManyIds`), expander (`WhenExpandingCollections/ForSteamAnswers`),
  workflow (`WhenAddingCollection/ForChoice`, `ForNestedCollections`, `ForSteamWarning`), the F13a workflow tests moved
  onto a shared `AddToQueueWorkflowTestBase`, and a container test.
- Integration: the expander on the replayed client with one batched fixture (an item and a collection).
