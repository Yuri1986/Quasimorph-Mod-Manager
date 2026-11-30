using QMM.Core.Library.Models;

namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// An installed mod with a newer version, as the update dialog lists it.
/// </summary>
/// <param name="Mod">The installed mod.</param>
/// <param name="Title">The title to show: the recorded title, else the manifest's name, else the folder.</param>
/// <param name="Remote">The newer version.</param>
public sealed record ModUpdateCandidate(InstalledMod Mod, string Title, RemoteModVersion Remote)
{
    /// <summary>
    /// When QMM installed the current version (UTC), if known.
    /// </summary>
    public DateTimeOffset? InstalledAt => Mod.State?.InstalledAt;
}