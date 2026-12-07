namespace QMM.Core.GameDetection.Models;

/// <summary>
/// Fixed facts about the game (see the spec's "Verified facts"): what the detectors and validators search for, its
/// file names and its Steam app.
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

    /// <summary>
    /// The game's executable in the GOG Windows build (also run under Wine or Proton on Linux).
    /// </summary>
    public const string WindowsExecutable = "Quasimorph.exe";

    /// <summary>
    /// The game's executable in a native Linux build.
    /// </summary>
    public const string LinuxExecutable = "Quasimorph.x86_64";

    /// <summary>
    /// Unity's data folder next to the executable.
    /// </summary>
    public const string DataFolder = "Quasimorph_Data";

    /// <summary>
    /// The game's mod list in the game data folder.
    /// </summary>
    public const string ModPrefsFileName = "modprefs.json";

    /// <summary>
    /// Unity's log of the last game start in the game data folder.
    /// </summary>
    public const string PlayerLogFileName = "Player.log";

    /// <summary>
    /// The game's Steam app ID, which its Workshop items belong to.
    /// </summary>
    public const uint SteamAppId = 2059170;

    /// <summary>
    /// <see cref="SteamAppId" /> as text, for URLs that must stay constants.
    /// </summary>
    public const string SteamAppIdText = "2059170";

    /// <summary>
    /// The Steam client link to a Workshop item's page, followed by the item ID: <c>steam://url/CommunityFilePage/&lt;id&gt;</c>.
    /// </summary>
    public const string SteamClientItemPagePrefix = "steam://url/CommunityFilePage/";
}