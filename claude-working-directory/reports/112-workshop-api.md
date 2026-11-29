# 112 — Steam Web API client (F12): report

2026-11-29 · plan: `plans/112-workshop-api.md`

## What was built

| Piece | Where |
| --- | --- |
| `IWorkshopApiClient`: `GetDetailsAsync(ids)`, `GetCollectionChildrenAsync(id)` | `QMM.Core/WorkshopApi/Abstractions` |
| `IWorkshopApiTransport`: one form POST with timeout, one retry, HTTP and JSON handling | `QMM.Core/WorkshopApi/Abstractions` |
| `WorkshopApiClient` (batching, mapping, app check), `SteamWebApiTransport` | `QMM.Core/WorkshopApi/Services` |
| Results and errors: `WorkshopApiResult<T>`, `WorkshopApiError`, `WorkshopApiErrorKind`, `WorkshopItemLookup` / `WorkshopItemStatus`, `WorkshopCollectionLookup` / `WorkshopCollectionStatus`, `WorkshopItemDetails`, `WorkshopApiOptions`; response DTOs | `QMM.Core/WorkshopApi/Models` |
| `AddQmmWorkshopApi()` (singleton options, transport, client), one line in `CompositionRoot` | `QMM.Core` root |
| `StubHttpMessageHandler` now also takes an async responder and records request bodies | `QMM.Tests.Common` |
| Replay handler and fixtures | `QMM.Tests.Integration/Support`, `Fixtures/SteamWebApi` |

## Acceptance criteria

| Criterion | Evidence |
| --- | --- |
| 250 IDs make three calls | `WorkshopApi/WhenGettingDetails/ForManyIds.TwoHundredFiftyIds_MakeThreeCallsOfAtMostOneHundred` (100, 100, 50) |
| An item for another app is rejected | `ForItemOfAnotherApp` (unit), `WhenReplayingSteamAnswers/ForItemDetails` (integration) |
| A timeout is retried once and then reported | `WhenCallingSteamWebApi/ForTimeout.IsRetriedOnce_ThenReportedAsTimeout` (2 requests, `Timeout` error) |

## Verification (Linux, cloud container, SDK 10.0.404)

- `dotnet build QMM.slnx`: 0 warnings, 0 errors. `dotnet format --verify-no-changes --severity info`: clean.
- Unit 118 passed, integration 14 passed (with F04 merged in). Windows and macOS: see the PR's CI.
- The Live tests (`WhenCallingLiveSteamApi/ForKnownMod`, `[Category("Live")]`) are selected by the nightly filter. Here
  they fail with a `Network` error, because the container proxy blocks `api.steampowered.com`. That at least shows the
  real network failure path returns an error instead of throwing.

## Decisions worth a look

- **Fixtures are hand-written, not recorded.** The container can't reach the Steam API. The JSON follows the
  documented shape, and the nightly Live test is the first real check. If it fails, fix the parsing and replace the
  fixtures with a real, trimmed answer.
- **Non-collection IDs:** I assumed `GetCollectionDetails` answers `result: 1` with no `children` for a plain item. Both
  that and a non-1 result are handled (`NotACollection` / `Unavailable`), and the Live test only asserts "not `Ok`".
- **Singleton client** although it holds no state, because CLAUDE.md names API clients as singletons.
- `WorkshopApiOptions.QuasimorphAppId` holds 2059170. If F11 (SteamCMD) needs it too, move it to a shared constant.
