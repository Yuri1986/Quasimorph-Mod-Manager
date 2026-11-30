using System.IO.Abstractions;

using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopScriptSource" /> that reads the file at <see cref="WorkshopScriptLocation" /> each time, so an
/// edited script takes effect on the next page without restarting QMM.
/// </summary>
public sealed class FileWorkshopScriptSource(IFileSystem fileSystem, WorkshopScriptLocation location) : IWorkshopScriptSource
{
    /// <inheritdoc />
    public async Task<string?> ReadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var script = await fileSystem.File.ReadAllTextAsync(location.Path, cancellationToken);
            return string.IsNullOrWhiteSpace(script) ? null : script;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}