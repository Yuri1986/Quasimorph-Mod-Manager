using QMM.Core.Library.Models;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// The pages a mod's "Source page" button opens.
/// </summary>
public interface IModPageLinks
{
    /// <summary>
    /// The mod's page on the web: the Workshop item page or the GitHub repository; <see langword="null" /> for archive and
    /// manual mods.
    /// </summary>
    Uri? WebPage(ModSource source);

    /// <summary>
    /// The Workshop item page in the Steam client (<c>steam://</c>); <see langword="null" /> for every other source.
    /// </summary>
    Uri? SteamClientPage(ModSource source);
}