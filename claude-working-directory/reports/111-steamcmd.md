# F11 — SteamCMD (report)

## Done

- Per-OS `ISteamCmdPlatform` (archive URL, executable, Linux hint) and `IExecutableFileMarker`.
- `ISteamCmdBootstrapper`: download with progress and cancellation, safe extraction, execute bits, `steamcmd +quit` once.
- `ISteamCmdClient.DownloadAsync(ids)`: one batched `+login anonymous +workshop_download_item 2059170 <id> ... +quit`, output to the log pane, only the English result lines count, missing line = failure, reported path used.
- Linux missing-library detection → "SteamCMD can't start because system libraries are missing." plus the distro hint.
- Wizard step 3 and Settings window: "Download SteamCMD" with progress, Cancel and status. After a successful download the default folder validates, so the wizard no longer opens on every start.
- Spec updated (wizard, Settings window, SteamCMD details). F11 ticked.

## Acceptance

- Test 1 (bootstrap part): wizard download path covered by view model and headless UI tests; the real bootstrap is the Live test.
- Test 4: the existing validator already fails when the folder is deleted (folder missing → invalid), so the guard dialog appears; no change needed.
- Test 15 (hint part): recorded Linux error outputs (missing loader, missing `libstdc++.so.6`) produce the hint in bootstrap and download.

## Not verified here

- The cloud container can't reach `steamcdn-a.akamaihd.net` (proxy 403), so the real bootstrap was not run locally. The nightly Live job (Windows, Linux) runs it; the exit code 0 rule for the first `+quit` run is checked there.
- macOS has no Live job; the macOS archive's layout (possible symlinks) is handled by the extractor but unverified.
