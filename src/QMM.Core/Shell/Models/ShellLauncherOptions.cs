namespace QMM.Core.Shell.Models;

/// <summary>
/// Timing of <c>ShellLauncher</c>.
/// </summary>
/// <param name="ExitWait">
/// How long to wait for the opener to exit. Some openers, such as <c>xdg-open</c> with certain browsers, keep running
/// while the browser is open; still running after this time counts as success, and the process is left alone.
/// </param>
public sealed record ShellLauncherOptions(TimeSpan ExitWait)
{
    /// <summary>
    /// The default: wait up to 3 seconds.
    /// </summary>
    public static readonly ShellLauncherOptions Default = new(TimeSpan.FromSeconds(3));
}