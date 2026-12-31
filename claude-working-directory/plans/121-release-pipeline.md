# 121 — Release pipeline (F21)

2026-11-29 · requested by the maintainer · brief: `plans/001-features.md`, F21

## Goal

A version tag produces a GitHub Release with the four builds (macOS as a `QMM.app` bundle) and `SHA256SUMS.txt`,
and the whole pipeline can be exercised without publishing anything.

## Decisions

- **macOS stays single-file inside the bundle.** `Contents/MacOS/` then holds only Mach-O files (`QMM` plus Avalonia's
  native `.dylib`s), which `codesign --deep --sign -` signs without the "non-code in Contents/MacOS" problems a
  multi-file publish (hundreds of `.dll`s) has. The CI smoke tests already run a single-file publish on macOS, so the
  runtime side is proven. Self-update on macOS only reveals the new bundle (spec), so the layout doesn't matter there.
- **Packaging script, not inline YAML:** `scripts/package-macos.sh` (bundle, `Info.plist` from the template in
  `src/QMM.App/Packaging/MacOS/`, icon, ad-hoc sign, `ditto` zip). Bundle ID `io.github.yuri1986.qmm`.
  `CFBundleShortVersionString` drops the pre-release suffix (Apple allows only digits and dots).
- **Asset check:** `scripts/verify-release-assets.sh <folder> <version>` checks the exact five names from the spec and
  that `SHA256SUMS.txt` lists each asset once and verifies. `scripts/tests/verify-release-assets.test.sh` tests it
  with generated folders (good, missing, extra, other version, no sums, tampered, incomplete sums).
- **Dry run:** `pull_request` (only when the release files change) and `workflow_dispatch` run every step except
  `gh release create`, with version `0.0.0-dryrun.<run number>`. `workflow_dispatch` only becomes usable once this is
  on `main`, so the PR trigger is what validates this change.
- **Smoke tests against the packaged output:** each runner unpacks its own asset and runs `--version` plus
  `QMM.Tests.Smoke` with `QMM_SMOKE_APP` pointing into it (macOS: after `codesign --verify`).
- **osx-x64 on `macos-15-intel`** so its smoke test runs natively, not under Rosetta.
- **Icon:** a placeholder (dark rounded square with three stacked bars, "mods") as `Assets/QMM.ico` (exe +
  window icon) and `Packaging/MacOS/QMM.icns`. Generated once with Pillow; replace both when a real icon exists.
- `gh release create --verify-tag`, so a release is never created for a tag that isn't on the remote.

## Tests

- Headless UI: `Shell/WhenOpeningMainWindow/ShouldShowTheAppIcon`.
- Script test above, run by the workflow's first job.
- The workflow dry run on the PR (all four RIDs, packaging, smoke tests, checksum verification).

## Out of scope

Pushing a real tag (needs the maintainer's go-ahead), notarization, Linux `.desktop`/AppImage.
