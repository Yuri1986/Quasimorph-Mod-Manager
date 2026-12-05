namespace QMM.Tests.E2E.Support.Models;

/// <summary>
/// What the post-release verification job (<c>.github/workflows/post-release.yml</c>) hands the GitHub update check.
/// </summary>
/// <param name="AppPath">An installed copy of a published release: Velopack's <c>current/QMM.exe</c> on Windows, the
/// AppImage on Linux.</param>
/// <param name="PublishedVersion">The version of the release just published.</param>
public sealed record PostReleaseSettings(string AppPath, string PublishedVersion);
