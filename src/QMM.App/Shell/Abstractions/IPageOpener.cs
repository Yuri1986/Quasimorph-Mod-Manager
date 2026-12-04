namespace QMM.App.Shell.Abstractions;

/// <summary>
/// Opens a web page (or a Steam client page) and shows an error dialog when that fails.
/// </summary>
public interface IPageOpener
{
    /// <summary>
    /// Opens <paramref name="page" />; <paramref name="description" /> names it in the error dialog ("the Workshop
    /// page").
    /// </summary>
    Task OpenAsync(Uri page, string description);
}