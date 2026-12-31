# 112 — Steam Web API client (F12)

2026-11-29 · requested by the maintainer · brief: `plans/001-features.md`, F12

## Goal

Keyless access to Workshop item details and collection children, so the queue (F13), updates (F18) and the
browser toolbar (F19) can check titles, `time_updated` and the app ID without touching HTTP themselves.

## Decisions

- **Concern folder `WorkshopApi/` in QMM.Core** (no OS calls, only `IHttpClientFactory`), with `Abstractions/`,
  `Models/`, `Services/`. Registration: `AddQmmWorkshopApi()` at the Core root, one line in `CompositionRoot`.
- **Two services, one job each:**
  - `IWorkshopApiTransport` / `SteamWebApiTransport`: one form-encoded POST to a Steam Web API path, with a per-attempt
    timeout, one retry, HTTP status and JSON handling. Never throws for network, timeout, HTTP or JSON problems; only
    the caller's own cancellation throws `OperationCanceledException`.
  - `IWorkshopApiClient` / `WorkshopApiClient`: batching (at most 100 IDs per call), form fields, mapping the
    response to QMM models, and the app ID check.
- **Typed errors as results, not exceptions.** Every call returns `WorkshopApiResult<T>`: either a value or a
  `WorkshopApiError` with a `WorkshopApiErrorKind` (`Network`, `Timeout`, `HttpStatus`, `InvalidResponse`).
  Per-item problems are part of the value: `WorkshopItemLookup.Status` is `Ok`, `Unavailable` (Steam's per-item
  `result` isn't 1, the code is kept) or `WrongApp` (`consumer_app_id` isn't 2059170). Wrong-app items carry no
  details, so callers can't use them by mistake.
- **Retry:** one retry for network errors, timeouts, HTTP 5xx and 429, after `RetryDelay` (default 1 s). No retry
  for other 4xx or a malformed body (retrying won't change them). Each batch retries on its own; if any batch still
  fails, the whole call fails (callers act on all IDs or none).
- **Timeout:** per attempt, `WorkshopApiOptions.Timeout` (default 30 s) through a linked `CancellationTokenSource`,
  so a timeout is told apart from the caller cancelling.
- **IDs:** `ulong`. Duplicates are dropped (first occurrence wins) before batching; results come back in request
  order. Steam sends 64-bit numbers (`publishedfileid`, `file_size`) as strings; the parser accepts both.
- **Collections:** `GetCollectionChildrenAsync(id)` returns `WorkshopCollectionLookup` with status `Ok`,
  `NotACollection` (result 1 but no children) or `Unavailable`, the child item IDs, and nested collection IDs
  (`filetype` 2) separately so F13 can decide whether to expand them.
- **Lifetime:** singleton client and transport (API clients, per CLAUDE.md), stateless apart from options; they take
  `IHttpClientFactory` and call `CreateClient(HttpClientNames.Default)` per request. Options are a singleton instance.
- **Logging:** `ILogger<T>`: `Warning` when an attempt fails and is retried or the call fails, `Debug` per request.

## Fixtures

The cloud container can't reach `api.steampowered.com` (proxy 403), so the replay fixtures are written from the
documented response shape, trimmed to the fields QMM reads (no descriptions, tags or creator data). The nightly
`[Category("Live")]` test checks the same parsing against the real API.

## Tests

- Unit (stub handler): 250 IDs make three calls of 100, 100, 50 with the right form fields; duplicates; wrong app;
  non-OK item result; string or number fields; timeout retried once then `Timeout`; 503 retried then success;
  404 not retried; network error; malformed JSON; caller cancellation throws; collection children, nested
  collections, not a collection.
- Integration: the registered client from `AddQmmCore()` + `AddQmmWorkshopApi()` with a replay handler that answers
  from `Fixtures/SteamWebApi/*.json` by endpoint and form body.
- Live: details of a known Quasimorph mod and a collection call against the real API.

## Out of scope

The UI that uses it (F13, F18, F19).
