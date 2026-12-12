using QMM.Core.GameDetection.Models;

namespace QMM.Tests.WebScript.Support.Models;

/// <summary>
/// Real Steam pages the live tests load that QMM itself never opens by address.
/// </summary>
public static class SteamPages
{
    /// <summary>
    /// The Quasimorph Workshop hub.
    /// </summary>
    public static readonly Uri Hub = new($"https://steamcommunity.com/app/{QuasimorphGame.SteamAppIdText}/workshop/");
}