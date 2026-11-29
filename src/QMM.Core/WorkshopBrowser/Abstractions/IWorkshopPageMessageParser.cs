using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Abstractions;

/// <summary>
/// Reads the JSON messages page scripts post to QMM. Pages are untrusted, so anything malformed is dropped.
/// </summary>
public interface IWorkshopPageMessageParser
{
    /// <summary>
    /// Parses <paramref name="body" />, a JSON object with a string <c>type</c>.
    /// </summary>
    /// <returns>The message, or <see langword="null" /> when the body isn't such an object. An ID that doesn't match
    /// <c>^\d{6,12}$</c> and a URL that isn't absolute http(s) are left out.</returns>
    WorkshopPageMessage? Parse(string? body);
}