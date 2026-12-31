# Two release-run failures on 2026-12-13

Both failures came from the CI environment or the test, not from QMM. A re-run passed each time.

## 1. Windows E2E `FromTheModsPage`, Release run 49172935570 (attempt 1)

`WorkshopBrowser/WhenAddingThePageToTheQueue/ShouldQueueTheItem.FromTheModsPage` failed after 7.6 s:
`Expected to contain "3348894966" but received "https://steamcommunity.com/workshop/browse/?appid=2059170"`.
40 of 41 Windows E2E tests passed. Attempt 2 passed 41 of 41.

Cause: a race in the test. On each pass the wait read the address bar. If the address didn't show the mod's ID yet and
the test had typed it less than 15 s earlier, the pass went on to return whether Add to queue was enabled. Each read
through Appium takes about a second. The address read still showed the start page, the mod's page then loaded, and the
Add to queue read found it enabled. So the wait ended, and the assertion checked the address read before the page
changed. The app is consistent: `WorkshopBrowserViewModel.SetCurrent` sets the URL, the address and the page kind
together.

Fix: a pass returns false while the address lacks the mod's ID. It ends the wait only after it sees the mod's address,
then Add to queue enabled, then the mod's address again. That last read is the address the assertion checks.

## 2. `apt-get update` 403, Release run 49135700721

"Publish linux-x64" failed in "Install Xvfb (Linux smoke tests)". `apt-get update` exited with code 100 because
packages.microsoft.com, a source the Ubuntu runner image ships, answered 403. Other jobs read the same source a minute
earlier without errors. QMM installs nothing from that source, because .NET comes from setup-dotnet.

Fix: `scripts/ci/apt-update.sh` (run as root) renames every source file that names packages.microsoft.com to
`*.disabled`. It then runs `apt-get update` up to 3 times, 15 s and then 30 s apart, with `Acquire::Retries=3`. Every
runner `apt-get update` in build.yml, e2e.yml, packages.yml and post-release.yml now uses it. The distro-container jobs
start from clean images without that source, so they are unchanged. `scripts/tests/apt-update.test.sh` covers it and
runs with the other script tests in build.yml.

The same change also fixes the vpk tools step in packages.yml. There, `if …; then sudo apt-get update && sudo apt-get
install …; fi` ignored a failed update under `bash -e`, so the step skipped installing squashfs-tools and zstd without
any error. It now runs the two commands on separate lines, so a failure stops the step.

## 3. Steam doesn't block a release (maintainer, 2026-12-13)

A test that checks the real Workshop needs the real Steam, so it can't be made immune to a Steam outage. Instead,
e2e.yml runs the flows marked `[Category("Steam")]` (11 on Windows, 7 on Linux) in a separate step. With the new input
`steam_blocking: false`, which only release.yml passes through full-suite.yml, a failure in that step doesn't fail the
job. The release is then published with a warning, and `scripts/ci/report-issue.sh` opens an issue. Pull requests, the
nightly run and manual full-suite runs keep `steam_blocking` true, so they still fail on Steam.
