namespace QMM.Core.Settings.Models;

/// <summary>
/// The fixed default values from the spec's settings table, for <c>SettingsDefaults</c> and for code that needs one of
/// them without the defaults service.
/// </summary>
public static class SettingDefaultValues
{
    /// <summary>
    /// The Quasimorph Workshop hub.
    /// </summary>
    public const string WorkshopHubUrl = "https://steamcommunity.com/app/2059170/workshop/";

    /// <summary>
    /// The list of every Quasimorph Workshop item, the default Workshop browser start page (and Home).
    /// </summary>
    public const string WorkshopBrowseUrl = "https://steamcommunity.com/workshop/browse/?appid=2059170";

    /// <summary>
    /// 10 MB.
    /// </summary>
    public const long LogFileSizeLimitBytes = 10 * 1024 * 1024;

    /// <summary>
    /// Two weeks.
    /// </summary>
    public const int LogRetentionDays = 14;

    /// <summary>
    /// One more download of an item Steam answered with "Busy".
    /// </summary>
    public const int SteamCmdBusyRetries = 1;
}