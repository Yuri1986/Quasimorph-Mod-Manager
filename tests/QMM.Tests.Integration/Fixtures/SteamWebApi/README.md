# Steam Web API fixtures

Answers replayed by `SteamWebApiReplayHandler` (F12). File name: `<method>_<id>[_<id>...].json`, with the IDs in the
order they're posted.

They follow the shape of real `GetPublishedFileDetails` / `GetCollectionDetails` answers, trimmed to the fields QMM
reads plus a few neighbours (no descriptions, tags, creator data or images), so the repository doesn't redistribute
Steam content. Steam sends 64-bit numbers (`publishedfileid`, `file_size`) as strings, and so do these files.
`3348894966` is the spec's example mod; the other IDs and all timestamps and sizes are placeholders. The nightly
`[Category("Live")]` test checks the same parsing against the real API.
