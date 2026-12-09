namespace QMM.App.Settings.Models;

/// <summary>
/// The names of the "QMM update channel" choices, as Settings shows them and as the update check names the channel.
/// </summary>
public static class QmmUpdateChannelLabels
{
    /// <summary>
    /// <c>QmmUpdateChannel.Stable</c>.
    /// </summary>
    public const string Stable = "Stable releases";

    /// <summary>
    /// <c>QmmUpdateChannel.ReleaseCandidate</c>.
    /// </summary>
    public const string ReleaseCandidate = "Release candidates";

    /// <summary>
    /// <c>QmmUpdateChannel.Developer</c>.
    /// </summary>
    public const string Developer = "Developer builds";
}