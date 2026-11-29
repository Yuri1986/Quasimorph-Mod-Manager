using System.Globalization;

using QMM.Core.Settings.Services;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// The Workshop browser's fixed addresses (spec "Workshop browser", start page and "Browse all").
/// </summary>
public static class WorkshopBrowserAddresses
{
    /// <summary>
    /// The host every page loaded in the browser belongs to.
    /// </summary>
    public const string SteamCommunityHost = "steamcommunity.com";

    /// <summary>
    /// The Quasimorph Workshop hub, the default start page.
    /// </summary>
    public static readonly Uri Hub = new(SettingsDefaults.WorkshopHubUrl);

    /// <summary>
    /// The list of every Quasimorph Workshop item ("Browse all").
    /// </summary>
    public static readonly Uri BrowseAll = new(string.Create(
        CultureInfo.InvariantCulture,
        $"https://steamcommunity.com/workshop/browse/?appid={WorkshopApiOptions.QuasimorphAppId}"));
}