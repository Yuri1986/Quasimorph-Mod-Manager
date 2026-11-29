namespace QMM.Core.WorkshopApi.Models;

/// <summary>
/// The Steam Web API methods QMM calls, relative to <see cref="WorkshopApiOptions.BaseAddress" />.
/// </summary>
public static class SteamWebApiPaths
{
    /// <summary>
    /// Item details, batched.
    /// </summary>
    public const string PublishedFileDetails = "ISteamRemoteStorage/GetPublishedFileDetails/v1/";

    /// <summary>
    /// Collection children.
    /// </summary>
    public const string CollectionDetails = "ISteamRemoteStorage/GetCollectionDetails/v1/";
}