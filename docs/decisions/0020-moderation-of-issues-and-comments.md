# 0020 — A workflow hides malicious issues and comments

- Date: 2026-12-08
- Status: requested by the maintainer on 2026-12-08; accepted when the maintainer merges it

## Context

The repository is public, and an issue got a malicious comment: an obfuscated PowerShell one-liner that downloads and
runs code. The same campaigns also post "download the fix" comments that link to a password-protected archive on a file
host or on GitHub. The maintainer removed the comment by hand and asked for an automatic filter.

A filter can't prevent the harm: GitHub e-mails new issues and comments to watchers before any workflow runs. What it
can do is take the item off the page within seconds, keep the evidence, and tell the owner.

## Decision

- **Workflow** `moderation.yml`, on issues (opened, edited, reopened) and issue comments (created, edited, which
  includes comments on pull requests). Pull request review comments and discussions are not covered.
- **Who is checked:** everyone except the owner, members and collaborators (`author_association`) and bots. First-time
  contributors and earlier contributors are checked.
- **Patterns** live in one file, `scripts/ci/moderation/rules.js`. "Strong" rules (invoke-expression, encoded
  PowerShell, `-f` string obfuscation, mshta, certutil and regsvr32 downloads, curl or wget piped into a shell) act on
  their own. "Weak" rules (file-host or link-shortener links, links to archives or executables, "password:", download
  cradles such as `irm`, the Win+R lure, base64 decoding) are common in honest posts, so they act only when two
  different weak rules match. Links into this repository never count, so its own release archives are safe to post.
  Text is normalized first (NFKC, zero-width characters, PowerShell's escape backtick inside a word, HTML entities).
- **Action:** a comment is hidden as spam (GraphQL `minimizeComment`), not deleted, so it can still be reported to
  GitHub. An issue body can't be hidden, so the issue is closed as not planned and locked as spam; the owner deletes it
  after reporting.
- **Alert:** one open issue per author, labelled `moderation` and assigned to the owner, with the item's link, the
  author, the matched rule names and what to do next. It never repeats the text. Later hits add a comment. A workflow
  warning names the same.
- **Tests:** `scripts/tests/moderation.test.sh` (Node's built-in test runner, no packages) runs with the other script
  tests in the Build workflow and covers every rule, the incident's one-liner, typical lures and honest posts that must
  stay visible.
- Cost: one short ubuntu-latest job per issue event from outside the project, free on a public repository.

## Consequences

- A regex filter is easy to get around (string concatenation, images, links to pages that host the payload). It is
  clean-up, not a defence. The defence during a wave of spam is GitHub's temporary interaction limits (Settings →
  Moderation options → Interaction limits), which stop new accounts from posting at the cost of turning away a genuine
  first-time reporter; blocking and reporting the account handles repeat attackers.
- A false positive hides an honest post until the owner unhides it from the alert's link; the fix is a rule change in
  `rules.js` with a test.
