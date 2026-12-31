# F17 — GitHub source (plan)

Spec: "From GitHub", "Mod sources and identity", "Download queue". Test repository for acceptance test 25:
`NBKRedSpy/QM_SortToTabs` (picked by the maintainer, 2026-11-29).

## Shape

Mirrors F13a (Core resolver + runner, App workflow) and F16 (Core preparer, App dialogs).

**Core `Secrets/`**
- `ISecretStore` (get / set / delete a named secret). Per-OS implementations live in QMM.Platform.
- `SecretNames.GitHubToken`.

**Core `GitHub/`**
- `IGitHubReleaseClient`: latest (`/releases/latest`), latest including pre-releases (`/releases`, newest
  non-draft), or one tag (`/releases/tags/<tag>`). Drafts are skipped. Sends the token when one is stored.
- `IGitHubResponseCache` (singleton): `ETag` + body per request URL in `<AppData>/github-cache.json`, so a
  `304 Not Modified` (free against the rate limit) can be answered from the stored body.
- 403 with `X-RateLimit-Remaining: 0`, or 429 → "GitHub rate limit reached, try again after <time>" from
  `X-RateLimit-Reset`. 404 → no release / no such repository. 401 → token refused.
- `IGitHubAssetSelector` (pure): archives among assets, `assetPattern` derivation (version numbers → `*`),
  pattern matching, and the choice (pattern → one archive → ask / zipball). The zipball choice is remembered as
  the pattern `:zipball`.
- `IGitHubChoices` (implemented by dialogs in QMM.App): choose an asset, confirm the zipball, choose mods of a
  pack.
- `IGitHubQueueCandidateResolver`: Add by ID/URL → queue entries (one release request per repository, asset
  chosen once at add time; tag, asset name and `publishedAt` kept in the entry). `.../releases/tag/<tag>` →
  `pinned`.
- `IGitHubDownloader`: streams the asset (redirects followed) into a staging folder with progress, capped like
  archives. The token goes only to `api.github.com` (zipball), never to the asset CDN.
- `IGitHubQueueRunner`: for each GitHub entry: release (pinned → its tag) → asset by the remembered pattern
  (asks again only when it matches 0 or several) → download → F16 `IImportPreparer` → mod picker → F10
  installer with `GitHubReleaseModSource`. A zipball without `modmanifest.json` fails with the "needs building"
  text. Staging is deleted in every case.
- `IGitHubTokenStore`: the token behind `ISecretStore`; also the real `IGitHubTokenStatus` (replaces F03's
  placeholder).

**Library model:** `GitHubModSource` gains `Pinned` (default false), so test 28 can be recorded.
**Queue:** `QueueEntry` gains `AssetName` (optional). Status resolver matches GitHub entries by owner/repo.

**Platform `Secrets/`:** Windows: DPAPI (`ProtectedData`, current user) file `<AppData>/secrets/<name>.dpapi`.
Linux: `<AppData>/secrets/<name>` created with mode `0600` (folder `0700`).

**App:** `DialogGitHubChoices` + asset picker dialog; AddToQueueWorkflow queues GitHub lines; the classifier no
longer rejects them; DownloadQueueWorkflow shows the trust notice once before GitHub entries run, then runs them
after the Workshop entries; queue rows show a GitHub icon, `owner/repo`, tag and asset; "Open page" opens the
release page. Settings window: a masked box to set the token on Save, and "Clear token".

## Tests
Unit: pattern derivation/matching, asset choice, client (ETag flow, 304 from cache, rate limit, 404, prerelease
pick, token header), resolver, runner (fakes), status resolver, classifier, view models, token store, Linux file
mode. Integration: recorded GitHub API answers + a local zip served by the stub handler through the real
preparer/installer; Live test against `NBKRedSpy/QM_SortToTabs` (`[Category("Live")]`).
