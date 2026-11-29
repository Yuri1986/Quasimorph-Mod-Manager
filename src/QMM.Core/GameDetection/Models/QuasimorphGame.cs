namespace QMM.Core.GameDetection.Models;

/// <summary>
/// Fixed facts about the game that the detectors search for (see the spec's "Verified facts").
/// </summary>
public static class QuasimorphGame
{
    /// <summary>
    /// The GOG product ID, also Heroic's app name for the game (<c>goggame-1429058266.info</c>).
    /// </summary>
    public const string GogProductId = "1429058266";

    /// <summary>
    /// The folder name of a typical install (<c>GOG Games/Quasimorph</c>) and Unity's product name.
    /// </summary>
    public const string Name = "Quasimorph";

    /// <summary>
    /// Unity's company name, the parent folder of the game data folder.
    /// </summary>
    public const string Company = "Magnum Scriptum LTD";
}