namespace QMM.App.Shell.Abstractions;

/// <summary>
/// Opens a web page (or a Steam client page) and explains a failure, logging it once as a warning.
/// </summary>
public interface IPageOpener
{
    /// <summary>
    /// The description of a page that has no better name: "Can't open the page".
    /// </summary>
    const string UnnamedPageDescription = "the page";

    /// <summary>
    /// Opens <paramref name="page" />; <paramref name="description" /> names it in the error dialog shown when that
    /// fails ("the Workshop page" gives "Can't open the Workshop page").
    /// </summary>
    Task OpenAsync(Uri page, string description);

    /// <summary>
    /// Opens <paramref name="page" /> without showing anything, for callers that show the failure themselves.
    /// </summary>
    /// <returns><see langword="null" /> when the page opened, otherwise why it didn't.</returns>
    Task<string?> TryOpenAsync(Uri page);
}