# 0022 — CODEOWNERS, pull request template and Dependabot version updates

- Date: 2026-12-13
- Status: asked for by the maintainer (2026-12-13)

## Context

The repository had Dependabot alerts and security updates switched on in its settings, but no `dependabot.yml`, so
package and action versions only moved when someone bumped them by hand. It also had no `CODEOWNERS` and no pull
request template.

Three facts shape the set-up:

- Claude opens pull requests under the maintainer's account, and GitHub doesn't let an author approve their own pull request.
  The main ruleset requires no approvals, only the checks `ubuntu-latest`, `windows-latest` and `full-suite`.
- Every pull request that changes more than docs runs the full suite's E2E jobs, and one that changes
  `Directory.Packages.props` also runs the release dry run and the Docker image (ADR 0015). Actions minutes are free
  on a public repository, but each extra pull request costs about an hour of runner time and a merge.
- The .NET SDK is pinned in `global.json` (with `latestPatch`) and in the Docker test image's tag, and the Velopack
  package must match `VPK_VERSION` in `packages.yml` (ADR 0007).

## Decision

- **`.github/CODEOWNERS`** names `@Yuri1986` for every path. Code-owner review stays off in the ruleset: requiring it
  would block every pull request Claude opens and so auto-merge. The file is ready for when collaborators join.
- **`.github/pull_request_template.md`**: Summary, Linked issue, Tests, and the definition of done from `CLAUDE.md` as
  a checklist. GitHub fills it in only in the web form; pull requests created through the API (Claude's) start with
  their own body, which follows the same headings below the attribution lines.
- **`.github/dependabot.yml`**, weekly on Monday, with a five-day cooldown on new versions:
  - NuGet: families that must share a version move together in one pull request, majors included (Avalonia; TUnit
    with Microsoft.Playwright, which TUnit.Playwright brings; TestableIO). All other minor and patch updates share one
    pull request. Any other major version gets its own pull request, so one breaking change doesn't hold back the rest.
    At most five NuGet pull requests are open at once.
  - Ignored: Velopack (bumped by hand with `VPK_VERSION`), and major versions of `Microsoft.Extensions.*` and
    `System.*`, which follow the .NET major of the SDK.
  - GitHub Actions: every action in one weekly pull request.
  - The SDK (`dotnet-sdk` ecosystem) and the Docker image (`docker` ecosystem) are left out: `global.json` and the
    image tag move together, by hand.
- `scripts/ci/pr-test-scope.sh` treats `.github/CODEOWNERS` and `.github/dependabot.yml` as docs only, so a change to
  them alone doesn't start E2E.

## How Dependabot pull requests pass the checks

- Dependabot pushes its branches to this repository, not to a fork, so the "approval for fork pull request workflows"
  setting doesn't hold them back; `pull_request` workflows run at once.
- Those runs get a read-only `GITHUB_TOKEN` and no Actions secrets. `build.yml`, `full-suite.yml` and the reusable
  workflows it calls use no secrets on pull requests, so the required checks run as for any other pull request.
- The ruleset requires no approval, so the "extra approval for unattributed changes" setting has no effect.
- Nobody merges them automatically. The maintainer, or a Claude thread asked to, merges a green Dependabot pull request, or
  enables auto-merge on it.

## Consequences

- About two pull requests a week at most, usually fewer: one for NuGet minor and patch versions, one for actions,
  plus the occasional family or major version.
- A merged NuGet bump changes `Directory.Packages.props`, an app change, so the next nightly publishes a developer
  build (ADR 0013). An actions bump doesn't.
- The SDK and Velopack still need a person to notice new versions.
