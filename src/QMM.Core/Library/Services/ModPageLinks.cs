using System.Globalization;

using QMM.Core.GameDetection.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Workshop.Abstractions;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModPageLinks" /> for Steam Community and GitHub.
/// </summary>
public sealed class ModPageLinks : IModPageLinks
{
    private readonly IWorkshopUrls _urls;

    public ModPageLinks(IWorkshopUrls urls)
    {
        ArgumentNullException.ThrowIfNull(urls);
        _urls = urls;
    }

    /// <inheritdoc />
    public Uri? WebPage(ModSource source) => source switch
    {
        WorkshopModSource workshop => _urls.DetailPage(workshop.WorkshopId),
        GitHubModSource gitHub => new Uri(
            $"https://github.com/{Uri.EscapeDataString(gitHub.Owner)}/{Uri.EscapeDataString(gitHub.Repo)}"),
        _ => null,
    };

    /// <inheritdoc />
    public Uri? SteamClientPage(ModSource source) => source is WorkshopModSource workshop
        ? new Uri(string.Create(CultureInfo.InvariantCulture, $"{QuasimorphGame.SteamClientItemPagePrefix}{workshop.WorkshopId}"))
        : null;
}