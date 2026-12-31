# 0016 — ConfigureAwait(false) in library code

- Date: 2026-12-06
- Status: decided by the maintainer (2026-12-06)

## Context

QMM.Core and QMM.Platform are library code: they hold the services, stores and platform adapters, and know nothing
about the UI. Until now most of their awaits captured the caller's synchronization context, which for every command is
Avalonia's UI thread. Each continuation therefore queued back onto the UI thread, and a single blocking wait on such a
task from the UI thread (or from anything holding it) deadlocks. It also meant that Core's file and network work kept
coming back to the UI thread between steps.

## Decision

- Every `await` in QMM.Core and QMM.Platform uses `.ConfigureAwait(false)`, including `await using` and
  `await foreach` (`.ConfigureAwait(false)` on the disposable or the enumerable).
- The rule is enforced by the analyzer CA2007, set to `warning` (an error, because warnings are errors) in a
  `.globalconfig` next to each of the two project files (`src/QMM.Core/.globalconfig`,
  `src/QMM.Platform/.globalconfig`). The `.editorconfig` stays unchanged, as CLAUDE.md requires.
- QMM.App and the test projects are not covered: view models and views need their continuations on the UI thread.
- Synchronous work behind an async signature (folder copies and deletes, process listing, the freedesktop trash) runs
  on the thread pool with `Task.Run`, as `WindowsRecycleBin` already did, so it never runs on the caller's thread.

## Why

- Deadlock safety: library code must not depend on the context of whoever calls it.
- Core's continuations no longer queue onto the UI thread, so long file work doesn't compete with input and rendering.
- An analyzer makes the rule impossible to forget; a `.globalconfig` scopes it to the two library projects without
  touching `.editorconfig`.

## Consequences

- After its first real await, Core runs on pool threads. Everything Core calls back into QMM.App — events
  (`IDownloadQueue.Changed`, `IModUpdateStatusCache.Changed`, `IOperationTracker.Changed`, `ILogFeed.EntryAdded`),
  `IProgress<T>` reports, `IOptionsMonitor` change callbacks, the change function passed to
  `ISettingsStore.UpdateAsync`, and the App implementations of Core interfaces (dialogs, prompts) — may run on a pool
  thread. QMM.App marshals each of them to the UI thread through `IUiDispatcher` (`Post`, `InvokeAsync`,
  `DispatchedProgress<T>`), and state those callbacks touch is either UI-thread-only (reached through the dispatcher)
  or thread-safe (`Interlocked`, locks). A value a callback needs from a view model is read on the UI thread before
  the call (for example the settings editors' values before `ISettingsStore.UpdateAsync`).
- Core singletons with mutable state must be thread-safe on their own (locks, `SemaphoreSlim`, `Volatile`,
  `Interlocked`, concurrent collections), since their methods can now run on several threads at once.
- Code after `await coreService.DoAsync()` in a view model still runs on the UI thread, because the view model's own
  await captures the context.
- Headless UI tests prove the marshalling on a real dispatcher with fakes whose tasks complete on a pool thread
  (`PoolThreadJsonFileStore<T>`).
