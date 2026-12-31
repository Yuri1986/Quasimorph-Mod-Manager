# 110 — Install pipeline, modprefs store, Remove (F10): report

2026-11-29 · plan: `plans/110-install-pipeline.md`

## Result

Implemented as planned. Locally on Linux: 613 unit tests and the 7 new integration tests pass, zero warnings, `dotnet format --verify-no-changes --severity info` leaves no diff. Spec updated (install path steps 3, 4, 7; writing `modprefs.json`; Remove; Rule 2).

## Notes for later features

- **F13 / F16 / F17:** implement `IModSource` per staged item (Workshop: `IsSameMod` by ID, `IsOwnFolderName` = `^<id>( |$)`, `AdoptsByUniqueModName = true`, `GetNewFolderName` from the "Mod folder naming" setting + `IFolderNameSanitizer.TruncateTitle`; GitHub/archive: return empty so the installer uses the sanitized UniqueModName). Call `IModInstaller.InstallAsync` after the guard; show `ModInstallResult.Warnings` and offer Required items for `MissingDependencies`. `ModInstallException` = mark the item Failed with its message.
- **F14:** `IModPrefsStore.LoadAsync` for enabled state and load position; `IModRemovalWorkflow.RemoveAsync(InstalledMod)` for Remove and "keep one".
- **F15:** enable/disable and reorder through `IModPrefsStore.UpdateAsync` (it skips no-op writes, so no backup churn).
- The duplicate dialog is shown from whatever context the installer runs in; call the installer from the UI context (no `ConfigureAwait(false)` before it), as the queue will.

## Choices worth a second look

- **Rule 3 copies back only config-like files** (`.txt`, `.ini`, `.cfg`, `.config`, `.json`, `.yaml`, `.yml`, `.toml`). The maintainer chose this after merge (follow-up PR) over copying back every missing file, so a DLL the author deleted can't come back. `.xml` is left out on purpose: mods ship XML data. A user file with another extension (a screenshot, say) is lost to the trash with `.qmm-old`, where it can still be restored.
- **Adoption by UniqueModName only takes untracked manual folders.** With test 6's setup (a `3469678797 …` folder and a manual `MCM`), the Workshop folder is adopted by ID and `MCM` triggers the duplicate dialog. Without the Workshop folder, `MCM` itself would be adopted and no dialog appears; that follows step 3.2 but differs from how test 6 reads in isolation.
- **Replace trashes the other folders** rather than installing into them; their user files go to the trash with them.
- A `.qmm-old` whose mod folder is missing at startup is renamed back (the swap stopped between its renames) instead of trashed, so a crash never loses the installed version.
- Backup timestamps are UTC (CLAUDE.md "UTC for stored times").
