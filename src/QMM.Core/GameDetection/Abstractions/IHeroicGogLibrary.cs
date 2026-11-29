namespace QMM.Core.GameDetection.Abstractions;

/// <summary>
/// Reads what the Heroic launcher (Linux, native or Flatpak) knows about the game. Implemented in
/// QMM.Platform/Linux. The file names and keys come from the spec and are unverified until F25.
/// </summary>
public interface IHeroicGogLibrary
{
    /// <summary>
    /// Returns the install paths of the game's entries in Heroic's GOG library (<c>gog_store/installed.json</c>).
    /// A missing file yields nothing; a malformed file is logged as one warning and yields nothing.
    /// </summary>
    Task<IReadOnlyList<string>> GetInstallPathsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the Wine or Proton prefixes named by Heroic's per-game config (<c>GamesConfig/1429058266.json</c>,
    /// key <c>winePrefix</c>). A missing file yields nothing; a malformed file is logged as one warning and yields
    /// nothing.
    /// </summary>
    Task<IReadOnlyList<string>> GetWinePrefixesAsync(CancellationToken cancellationToken = default);
}