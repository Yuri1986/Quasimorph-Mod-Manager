using System.Globalization;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModPageLinks" /> for Steam Community and GitHub.
/// </summary>
public sealed class ModPageLinks : IModPageLinks
{
    /// <inheritdoc />
    public Uri? WebPage(ModSource source) => source switch
    {
        WorkshopModSource workshop => new Uri(
            string.Create(CultureInfo.InvariantCulture, $"https://steamcommunity.com/sharedfiles/filedetails/?id={workshop.WorkshopId}")),
        GitHubModSource gitHub => new Uri(
            $"https://github.com/{Uri.EscapeDataString(gitHub.Owner)}/{Uri.EscapeDataString(gitHub.Repo)}"),
        _ => null,
    };

    /// <inheritdoc />
    public Uri? SteamClientPage(ModSource source) => source is WorkshopModSource workshop
        ? new Uri(string.Create(CultureInfo.InvariantCulture, $"steam://url/CommunityFilePage/{workshop.WorkshopId}"))
        : null;
}