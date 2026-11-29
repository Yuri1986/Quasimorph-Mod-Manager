# GitHub REST API fixtures

Answers replayed by the GitHub on-disk tests (F17). File name: `<owner>_<repo>_<endpoint>.json`.

They follow the shape of real `GET /repos/{owner}/{repo}/releases/latest` answers, trimmed to the fields QMM reads
(`tag_name`, `name`, `draft`, `prerelease`, `published_at`, `html_url`, `zipball_url`, `assets[].name`,
`assets[].browser_download_url`, `assets[].size`). They are hand-written, because the cloud build's proxy blocks
`api.github.com`: tags, dates, asset names and sizes are placeholders, not a copy of the real repository.
`NBKRedSpy/QM_SortToTabs` is the repository Jerzy picked for spec acceptance test 25; the nightly
`[Category("Live")]` test (`WhenCallingLiveGitHub/ForAcceptanceTestRepository`) reads the real API.
