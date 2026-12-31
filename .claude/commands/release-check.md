---
description: Check that the repository is ready to tag a release
---
Check release readiness for the version given in $ARGUMENTS (for example `1.2.0` or `1.2.0-rc.1`; developer builds
are automatic), without tagging or pushing.

1. Confirm the working tree is clean and on an up-to-date `main` (`git fetch`, `git status`).
2. Confirm `$ARGUMENTS` is `X.Y.Z` or `X.Y.Z-rc.N` (`scripts/ci/versions.sh kind $ARGUMENTS` prints `stable` or `rc`)
   and that `v$ARGUMENTS` doesn't exist yet (`git ls-remote --tags origin`).
3. Run the Definition of done from CLAUDE.md: build with 0 warnings, `dotnet format --verify-no-changes --severity info`,
   cleanup leaves no diff, default tests pass.
4. Publish once for the current RID with `-p:Version=$ARGUMENTS` and check that `QMM --version` prints exactly `$ARGUMENTS`.
5. Read `.github/workflows/packages.yml` and confirm the asset names still match docs/spec.md
   (`QMM-<version>-linux-x64.tar.gz`, `SHA256SUMS.txt`, and the Velopack assets: `Setup.exe`, the portable zip, the
   AppImage, and per RID the full `.nupkg` and `releases.<rid>.json`).
6. Run `scripts/tests/verify-release-assets.test.sh` (the release job checks the real assets with `scripts/verify-release-assets.sh`).
7. Report go / no-go. Releasing is the maintainer's step: Actions → Release → Run workflow on `main` with the version's `X.Y.Z`
   and its kind (`stable` or `rc`); the run numbers the RC itself (`scripts/ci/versions.sh next-release`), so confirm
   that `$ARGUMENTS` is the number it will take (one above the highest existing `X.Y.Z-rc.N`).
