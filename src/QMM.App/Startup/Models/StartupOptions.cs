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
}