# Steam Workshop page fixtures

Detail pages replayed to `WorkshopRequiredItemsClient` (issue #39). Copies of the trimmed pages in
`tests/QMM.Tests.WebScript/Fixtures/` (structure only, invented titles, no Steam text, images or scripts), so the C#
page reader and `workshop.js` are tested against the same markup. The nightly `[Category("Live")]` test reads a real
page.
