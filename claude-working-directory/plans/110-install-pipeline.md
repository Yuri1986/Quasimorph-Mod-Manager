# 110 — Install pipeline, modprefs store, Remove (F10): plan

2026-11-29 · brief: `plans/001-features.md` → F10 · spec: "Install path", "Rules", "Game data folder", "Enable, disable and load order" (writing `modprefs.json`), "Remove", "Mod sources and identity"

## Shape

New Core concerns, one service per step, composed by `AddQmmInstallation()`:

| Concern | Type | Job |
| --- | --- | --- |
| `Installation` | `IModSource` | One staged mod from a source (Workshop, GitHub, archive implement it in F13/F16/F17): source folder, title, state source, `timeUpdated`, and the source-specific naming answers (same mod? own folder name? adopts by UniqueModName? new folder name) plus step 9 clean-up. |
| | `IModRootLocator` | Step 2: root or single wrapped subfolder, manifest validated. |
| | `ITargetFolderSelector` | Step 3: tracked → adopted by name → (Workshop) adopted manual folder by UniqueModName → new name, `" (2)"` on a clash with another mod. |
| | `IDuplicateResolver` | Step 4: replace / keep both / cancel. App implements it with a dialog. |
| | `IModFolderSwapper` | Step 5 + Rules 2–3: `.qmm-tmp` copy, `.qmm-old` rename, rollback, copy back user files, trash `.qmm-old`. |
| | `IModInstaller` | Orchestrates 2–9; after the swap the bookkeeping isn't cancelled and its failures become warnings. |
| | `IInstallLeftoverCleaner` | Startup clean-up of `.qmm-tmp` / `.qmm-old` (restores a `.qmm-old` whose mod folder is missing). |
| `ModPrefs` | `IModPrefsStore` (singleton, lock) | `LoadAsync` → F09's `ModLoadOrder` (null when the game data folder isn't set); `UpdateAsync(change)` with backup, rotation (10), atomic write, unknown keys kept. |
| `Removal` | `IModRemover` | Trash, state, `Order`/`Disabled` (skipped when the game data folder isn't set or a duplicate still provides the name). |

App: `DialogDuplicateResolver`, `IStartupInstallCleanup` (run in the background from `App.OnFrameworkInitializationCompleted`), `IModRemovalWorkflow` (guard → confirm → tracker → remover → dialogs) for F14's per-mod Remove and "keep one".

## Decisions

- Spec's menu table has no Remove item, so "Mods → Remove wired in the shell" becomes the `IModRemovalWorkflow` that F14 binds per mod (agreed with the F14 thread).
- Replace = install into the target, then trash the other folders (keeps the target's user files).
- No concrete `IModSource` here: the brief says sources implement it later. Tests use `FakeModSource`.

## Tests

Unit (in-memory file system, real services through `Tests.Common/Installation/Services/InstallPipeline`): naming order, duplicate answers, user files, root location, leftovers, modprefs read/write/backups/failed replace, remover, removal workflow, duplicate dialog, container. Integration (real temp folder, `FaultInjectingFileSystem` for failing folder renames): acceptance test 7, failed swap at both renames, interrupted-swap clean-up, backup rotation, acceptance test 10.
