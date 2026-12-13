## Summary

<!-- What changes and why, in a few sentences. -->

## Linked issue

<!-- "Fixes #123" closes the issue on merge; "Part of #123" doesn't. Write "None" if there is none. -->

## Tests

<!-- The tests added or changed, what you ran, and anything that still needs a manual check. -->

## Definition of done (CLAUDE.md)

- [ ] Builds on Windows and Linux with zero warnings.
- [ ] `dotnet format --verify-no-changes --severity info` passes, and a cleanup run produces no diff.
- [ ] New code has tests; a bug fix has a test that fails without it.
- [ ] No unapproved SOLID exception, and no new guardrail allow-list entry or RS0030 suppression without approval.
- [ ] Service lifetimes follow the rules; one type per file.
- [ ] `docs/spec.md` is updated if behaviour changed.
