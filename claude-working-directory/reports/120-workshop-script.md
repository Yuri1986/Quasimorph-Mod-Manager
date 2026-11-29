# 120 — Workshop page script (F20): report

2026-11-29

## What was built

- `src/QMM.App/Assets/workshop.js`: badges on browse and hub tiles ("Add" / "✓ Installed" / "– Queued"), a banner on
  detail pages, Subscribe and "Install Steam" hidden by an injected style, Required items posted to QMM, a debounced
  observer for re-renders, `window.qmmSetState`, one `notiles` message when selectors find nothing. Safe to run more
  than once. It ships as a file next to the executable (publish folder, plain archives, Velopack package).
- C#: `IWorkshopScriptSource`, `IWorkshopPageStateScript`, `IWorkshopPageScriptHost`, `IInstalledWorkshopItems`,
  `IRequiredItemsOffer`; the browser view model now handles `add`, `remove`, `required` and `notiles`.
- `release.yml` puts `Assets/workshop.js` into the plain archives. CI and the Docker image install Playwright's WebKit
  next to Chromium. `nightly.yml`'s placeholder became the weekly Steam markup check, and the daily Live job skips
  those tests.
- Spec updated: "In-page badges", "Required items", "Release pipeline".

## Required items: what is verified and what isn't

- **Verified (page text only):** item 3842888790 has a "Required items" heading and links to 3732022272, 3776322157
  and 3782563603 under `/workshop/filedetails/?id=`.
- **Not verified:** the class names `#RequiredItems` / `.requiredItemsContainer`, Steam's tile classes and
  `.header_installsteam_btn`. The cloud proxy blocks Steam, so the fixtures are hand-written to the structure known
  from Steam's pages, not trimmed copies of live HTML. The heading fallback covers a renamed container while Steam
  shows English. The weekly live job (or Jerzy's saved HTML of the page) settles it; then replace the fixtures with
  trimmed real snapshots.

## Tests

- Unit 1113/1113 (28 new), UI 47/47, Integration 52 passed + 3 Live skipped, Smoke 2/2, WebScript Chromium 20/20.
- WebKit (19 tests) couldn't run here: the proxy blocks Playwright's WebKit download (`QMM_SKIP_WEBKIT=1`). CI runs
  them on both OSes.
- `dotnet format --verify-no-changes --severity info` clean; build has 0 warnings.

## Open

1. Confirm the selectors against real HTML (Jerzy's saved page, or the first `steam-markup-check` run via
   `workflow_dispatch` with `job: steam-markup-check`).
2. Manual check on Windows (spec test 12): hub badges, "Add" on two tiles queues them, installed mods show ✓, Subscribe
   hidden on a detail page, Required items question after adding 3842888790, "Download queue" installs both.
3. The Velopack AppImage is read-only, so `workshop.js` can't be edited in place there. If that matters, a
   `<AppData>/workshop.js` override is a small follow-up.
