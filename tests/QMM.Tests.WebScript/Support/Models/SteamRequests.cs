namespace QMM.Tests.WebScript.Support.Models;

/// <summary>
/// The <c>NotInParallel</c> key of the tests that load real Steam pages: Steam answers a burst of parallel requests
/// with its "too many requests" page, so these run one at a time.
/// </summary>
public static class SteamRequests
{
    /// <summary>
    /// The shared key.
    /// </summary>
    public const string Key = "steamcommunity.com";
}