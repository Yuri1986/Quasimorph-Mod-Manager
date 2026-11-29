---
description: Check that the repository is ready to tag a release
---
Check release readiness for the version given in $ARGUMENTS (for example `1.2.0`), without tagging or pushing.

1. Confirm the working tree is clean and on an up-to-date `main` (`git fetch`, `git status`).
2. Confirm `v$ARGUMENTS` is a valid SemVer tag that doesn't exist yet (`git tag -l`).
3. Run the Definition of done from CLAUDE.md: build with 0 warnings, `dotnet format --verify-no-changes --severity info`,
   cleanup leaves no diff, default tests pass.
4. Publish once for the current RID with `-p:Version=$ARGUMENTS` and check that `QMM --version` prints exactly `$ARGUMENTS`.
5. Read `.github/workflows/release.yml` and confirm the asset names still match docs/spec.md
   (`QMM-<version>-win-x64.zip`, `-linux-x64.tar.gz`, `-osx-arm64.zip`, `-osx-x64.zip`, `SHA256SUMS.txt`).
6. Run `scripts/tests/verify-release-assets.test.sh` (the release job checks the real assets with `scripts/verify-release-assets.sh`).
7. Report go / no-go. Tagging is Jerzy's step: `git tag v$ARGUMENTS && git push origin v$ARGUMENTS`.
