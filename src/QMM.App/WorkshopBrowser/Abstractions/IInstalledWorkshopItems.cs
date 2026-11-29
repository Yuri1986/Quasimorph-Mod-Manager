namespace QMM.App.WorkshopBrowser.Abstractions;

/// <summary>
/// The Workshop items in the mods folder, as the library's last scan found them, for the page script's badges and the
/// Required items offer.
/// </summary>
public interface IInstalledWorkshopItems
{
    /// <summary>
    /// Raised after the library changed, on the UI thread.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// The installed Workshop IDs.
    /// </summary>
    IReadOnlySet<ulong> Ids { get; }
}