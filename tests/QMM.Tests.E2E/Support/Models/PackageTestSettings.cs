namespace QMM.Tests.E2E.Support.Models;

/// <summary>
/// What the package life-cycle job (<c>.github/workflows/package-tests.yml</c>) hands the update flow.
/// </summary>
/// <param name="AppPath">The installed copy to start: Velopack's <c>current/QMM.exe</c> on Windows, the AppImage on
/// Linux.</param>
/// <param name="FeedFolder">The local Velopack feed with the higher version, passed as <c>--update-feed</c>.</param>
/// <param name="NewVersion">The version the feed offers.</param>
/// <param name="AppDataFolder">The <c>&lt;AppData&gt;</c> the installed copy uses by default, which survives its
/// restart.</param>
public sealed record PackageTestSettings(string AppPath, string FeedFolder, string NewVersion, string AppDataFolder);