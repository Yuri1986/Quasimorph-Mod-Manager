# 120 — Workshop page script (F20): plan

2026-11-29

Spec: "In-page badges", "Required items". CLAUDE.md: UI testing layer 3.

## Design

- **`src/QMM.App/Assets/workshop.js`** (copied next to the executable, not embedded, so it stays editable): setup flag
  (`window.__qmmWorkshop`; a second run only redraws), injected `<style>` that hides Subscribe and "Install Steam",
  tile badges on browse and hub pages, a banner on detail pages, Required items read from the detail page, a 500 ms
  debounced `MutationObserver` that ignores its own mutations (`takeRecords()` after each draw), `window.qmmSetState`,
  and one `notiles` message when a browse or hub page shows no tiles after 5 s.
- **Core `WorkshopBrowser/`:** `IWorkshopScriptSource` (`FileWorkshopScriptSource`, reads the file on each run, null
  when missing), `IWorkshopPageStateScript` (the `qmmSetState` call with string IDs), `WorkshopPageMessage` gains the
  `add` / `remove` / `required` / `notiles` types and `RequiredItems`, parsed and ID-validated by the existing parser.
- **App `WorkshopBrowser/`:** `IWorkshopPageScriptHost` (singleton: runs the script after each completed navigation
  and History API change, pushes the state then and after each queue or library change, coalesced per UI turn),
  `IInstalledWorkshopItems` (the library view's rows), `IRequiredItemsOffer` (confirmation listing the missing items,
  then `IAddToQueueWorkflow.AddInputsAsync`). The browser view model routes the page's messages: `add` takes the
  toolbar's path (guard, add, Required items offer), `remove` takes the item off the queue, `required` is remembered
  per item, `notiles` is logged.
- No inject-at-document-creation API exists (F19 finding), so the script runs after each navigation.

## Required items selector

The cloud proxy blocks `steamcommunity.com`, and the web fetcher returns page text without markup. From the text of
item 3842888790: a "Required items" heading, "This item requires all of the following other items", and links to
`/workshop/filedetails/?id=` for three items. The script tries known container selectors first, then the heading text
(bounded to three ancestor levels so "More from this author" isn't taken). The weekly live job checks it against that
item. The maintainer was asked for the saved HTML of that page to confirm the class names.

## Tests

- Unit: message parsing (required lists), state script, script file, host, offer, view model message routing,
  composition.
- WebScript (Playwright, Chromium and WebKit): hand-written fixtures shaped like Steam's browse, hub and detail pages
  (structure only, invented titles), served on the real Steam addresses through routing.
- Weekly live job `steam-markup-check` in `nightly.yml`: the same assertions on the real pages
  (`[Category("SteamMarkup")]`), and an issue (or a comment on the open one) when they fail.
