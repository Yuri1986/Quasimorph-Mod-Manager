using QMM.Core.Settings.Models;

namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// The Workshop browser's fixed addresses (spec "Workshop browser": the default start page).
/// </summary>
public static class WorkshopBrowserAddresses
{
    /// <summary>
    /// The list of every Quasimorph Workshop item: the default start page, and where Home goes when the start page
    /// setting is unusable.
    /// </summary>
    public static readonly Uri BrowseAll = new(SettingDefaultValues.WorkshopBrowseUrl);
}