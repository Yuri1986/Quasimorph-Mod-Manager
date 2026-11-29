---
description: Build and run every default test project (no Live, no E2E)
---
Run the default test suite on this machine and report the result.

1. `dotnet build QMM.slnx` — must end with 0 warnings and 0 errors.
2. `dotnet test --solution QMM.slnx --treenode-filter "/*/*/*/*[(Category!=Live)&(Category!=E2E)]"`
   - On Linux without a display, prefix it with `xvfb-run -a` (the smoke and UI tests open windows).
   - If Playwright's browsers aren't installed, either run `pwsh tests/QMM.Tests.WebScript/bin/Debug/net10.0/playwright.ps1 install chromium webkit`
     or set `QMM_CHROMIUM_EXECUTABLE` to an existing Chromium binary and `QMM_SKIP_WEBKIT=1`.
3. Report the totals per project. For failures, re-run only the failing project while fixing.
