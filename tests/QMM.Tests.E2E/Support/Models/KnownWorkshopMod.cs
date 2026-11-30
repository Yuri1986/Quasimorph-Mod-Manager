namespace QMM.Tests.E2E.Support.Models;

/// <summary>
/// The real Workshop item the live flows use: Double Backpack Size, small and stable, the same item the live SteamCMD
/// and Steam Web API integration tests use.
/// </summary>
public static class KnownWorkshopMod
{
    /// <summary>
    /// Its Workshop ID.
    /// </summary>
    public const string Id = "3348894966";

    /// <summary>
    /// Its Workshop page.
    /// </summary>
    public const string Page = "https://steamcommunity.com/sharedfiles/filedetails/?id=" + Id;
}