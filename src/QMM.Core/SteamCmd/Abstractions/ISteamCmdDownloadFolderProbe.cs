namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Looks for a Workshop item in SteamCMD's download folder, for an item SteamCMD printed no result line for.
/// </summary>
public interface ISteamCmdDownloadFolderProbe
{
    /// <summary>
    /// Returns <c>&lt;steamCmdFolder&gt;/steamapps/workshop/content/&lt;appId&gt;/&lt;id&gt;</c> when it holds at least
    /// one file and its newest file was written at or after <paramref name="notBefore" /> (so a folder left by an
    /// earlier run doesn't count); otherwise <see langword="null" />.
    /// </summary>
    string? FindDownloadedItem(string steamCmdFolder, ulong id, DateTimeOffset notBefore);
}