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

## Live verification (2026-11-29)

The cloud proxy blocks Steam, so the selectors were confirmed by running the markup check on GitHub's runners
(`nightly.yml`, `job: steam-markup-check`, from this branch). Its `WhenRefreshingFixtures` test prints the markup the
script depends on.

- **Detail page (3842888790):** `#RequiredItems.requiredItemsContainer` with `a > div.requiredItem` per item, under
  `div.rightSectionTopTitle` "Required items"; `.game_area_purchase_game` with `#SubscribeItemBtn`;
  `a.header_installsteam_btn`. All as the script expected.
- **Browse page and hub:** both are now React pages with hashed class names. There is no `.workshopItem` or
  `[data-publishedfileid]`, and each tile sits in nested `.Panel` elements, with the image link and the title link in
  different `.Panel`s. The first version would have drawn two badges per item there. The tile rule now takes the
  smallest ancestor that holds every link to the item. The browse fixture now has that structure, and the live tests
  check that no tile is nested in another tile of the same item.
- **A second detail page:** one run got a new React detail page (hashed class names, header with an
  "Install Steam" link, no `#RequiredItems`, no `.game_area_purchase_game`); the next nine loads were the classic page
  again, so Steam seems to be testing it. On it the script finds no Required items and can't hide Subscribe; the
  toolbar still works. The live check now retries up to three loads and fails only when the classic page never comes
  (the rollout signal). Supporting the React page needs its markup, which the dump test prints when it is served.
- The fixtures follow the live structure but are still hand-written (invented titles, no Steam text), as CLAUDE.md
  asks.

## Tests

- Unit 1113/1113 (28 new), UI 47/47, Integration 52 passed + 3 Live skipped, Smoke 2/2, WebScript Chromium 20/20.
- WebKit (19 tests) couldn't run here: the proxy blocks Playwright's WebKit download (`QMM_SKIP_WEBKIT=1`). CI runs
  them on both OSes.
- `dotnet format --verify-no-changes --severity info` clean; build has 0 warnings.

## Open

1. Manual check on Windows (spec test 12): hub badges, "Add" on two tiles queues them, installed mods show ✓, Subscribe
   hidden on a detail page, Required items question after adding 3842888790, "Download queue" installs both.
2. The Velopack AppImage is read-only, so `workshop.js` can't be edited in place there. If that matters, a
   `<AppData>/workshop.js` override is a small follow-up.
