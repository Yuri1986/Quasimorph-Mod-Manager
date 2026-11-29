# 109 — Library core (F09): report

2026-11-29

## Result

`QMM.Core/Library/` adds the manifest parser, Workshop ID / source detection, the `state.json` store with the four
source kinds, the scanner, the folder-name sanitizer and the problem detector, registered by `AddQmmLibrary()`.
Design decisions are in `plans/109-library-core.md`; spec clarifications went into `docs/spec.md` (folder names,
Workshop ID detection, Rule 1).

## Verification (Linux container, SDK 10.0.404)

- `dotnet build QMM.slnx`: zero warnings.
- `dotnet format QMM.slnx --verify-no-changes --severity info`: clean.
- `QMM.Tests.Unit`: 367 passed, 0 failed (84 new tests in `Library/` and the container test).
- Windows and macOS: CI.

## Notes for later features

- F10: build new folder names as `"<id> " + TruncateTitle(Sanitize(title))`, fall back to `"<id>"` when the
  sanitized title is empty; call `IModStateStore.SetAsync` after the swap.
- F14: call `IModsFolderResolver.Resolve(settings)`, then `IModScanner.ScanAsync`, then `IModProblemDetector.Detect`
  with the `modprefs.json` order (or `null` when the game data folder isn't set).
- Folder keys in `state.json` are case-insensitive, so `MCM` and `mcm` on Linux share one entry. Unlikely in
  practice; revisit if it ever matters.
- Manifest file names are matched case-insensitively. Whether the native Linux game would load a `ModManifest.json`
  is unverified; under Wine/Proton it would.
