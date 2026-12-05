namespace QMM.App.Startup.Models;

/// <summary>
/// Options parsed from the command line.
/// </summary>
/// <param name="ShowVersion">Print the informational version and exit.</param>
/// <param name="AppDataPath">Overrides the platform app-data folder when set.</param>
/// <param name="ExitAfterStartup">Close the app as soon as the main window has opened.</param>
public sealed record StartupOptions(bool ShowVersion, string? AppDataPath, bool ExitAfterStartup)
{
    /// <summary>
    /// The options used when no arguments are given.
    /// </summary>
    public static StartupOptions Default { get; } = new(false, null, false);

    /// <summary>
    /// The <c>--&lt;Setting&gt;=&lt;value&gt;</c> arguments, which override settings for this run.
    /// </summary>
    public IReadOnlyList<string> SettingArguments { get; init; } = [];

    /// <summary>
    /// The version Velopack just updated QMM to (its <c>OnRestarted</c> hook), or <see langword="null" /> when this run
    /// doesn't follow an update.
    /// </summary>
    public string? UpdatedToVersion { get; init; }

    /// <summary>
    /// A Velopack feed (a local folder or an <c>http(s)</c> URL) that replaces GitHub for this run's self-update, or
    /// <see langword="null" /> for GitHub. Test-only (<c>--update-feed</c>): the package tests update an installed copy
    /// without publishing a release. Never saved.
    /// </summary>
    public string? UpdateFeed { get; init; }

    /// <summary>
    /// A local port on which the Workshop browser's WebView2 serves the Chrome DevTools Protocol, or
    /// <see langword="null" /> for none. Test-only (<c>--webview-debug-port</c>): the Windows E2E flows attach
    /// Playwright to the real page. Never saved. Other engines ignore it.
    /// </summary>
    public int? WebViewDebugPort { get; init; }

    /// <summary>
    /// A GitHub REST API address that replaces <c>https://api.github.com/</c> for this run, or <see langword="null" />
    /// for GitHub's. Test-only (<c>--github-api</c>): the E2E scenarios serve releases from a local fake. Never saved.
    /// </summary>
    public Uri? GitHubApi { get; init; }
}