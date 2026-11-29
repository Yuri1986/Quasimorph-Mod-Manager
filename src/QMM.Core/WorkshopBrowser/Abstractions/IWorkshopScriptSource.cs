namespace QMM.Core.WorkshopBrowser.Abstractions;

/// <summary>
/// Reads the editable page script <c>Assets/workshop.js</c> (spec "In-page badges").
/// </summary>
public interface IWorkshopScriptSource
{
    /// <summary>
    /// Reads the script.
    /// </summary>
    /// <returns>The script, or <see langword="null" /> when the file is missing, empty or unreadable (the browser then
    /// works without badges, spec acceptance test 13).</returns>
    Task<string?> ReadAsync(CancellationToken cancellationToken = default);
}