using QMM.Core.Settings.Services;

namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// The Workshop browser's fixed addresses (spec "Workshop browser": the hub and the default start page).
/// </summary>
public static class WorkshopBrowserAddresses
{
    /// <summary>
    /// The host every page loaded in the browser belongs to.
    /// </summary>
    public const string SteamCommunityHost = "steamcommunity.com";

    /// <summary>
    /// The Quasimorph Workshop hub.
    /// </summary>
    public static readonly Uri Hub = new(SettingsDefaults.WorkshopHubUrl);

    /// <summary>
    /// The list of every Quasimorph Workshop item: the default start page, and where Home goes when the start page
    /// setting is unusable.
    /// </summary>
    public static readonly Uri BrowseAll = new(SettingsDefaults.WorkshopBrowseUrl);
}