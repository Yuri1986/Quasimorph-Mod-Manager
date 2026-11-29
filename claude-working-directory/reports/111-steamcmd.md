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

## Live results (nightly job run on the branch, 2026-11-29)

- Linux (ubuntu-latest): the bootstrap's first `+quit` exits with 0.
- Windows (windows-latest): `steamcmd.exe` exits with 7 after updating itself; the second `+quit` run exits with 0. The bootstrapper now runs `+quit` once more after a non-zero exit.
- Both: a fresh SteamCMD fails the first `workshop_download_item` with `Failure` (its workshop log: "No workshop depot defined, skipping non-legacy item"). The client now retries the failed items once in a second batched call, after which `3348894966` downloads on both OSes. The Live test prints SteamCMD's own logs when the download fails.
- After these fixes the Live job is green on Windows and Linux.

## Not verified

- The cloud container can't reach `steamcdn-a.akamaihd.net` (proxy 403); everything real ran on GitHub runners.
- macOS has no Live job; the macOS archive's layout (possible symlinks) is handled by the extractor but unverified.
