using System.Globalization;
using System.IO.Abstractions;

using Microsoft.Extensions.Options;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Models;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Workshop.Services;

/// <summary>
/// <see cref="IWorkshopModSourceFactory" />: names a new install <c>"&lt;id&gt; &lt;title&gt;"</c> (sanitized and cut to
/// 60 text elements), or <c>"&lt;id&gt;"</c> when the title is empty, the API call failed, or the "Mod folder naming"
/// setting asks for the ID only.
/// </summary>
public sealed class WorkshopModSourceFactory(
    IFileSystem fileSystem,
    IFolderNameSanitizer sanitizer,
    IOptionsMonitor<QmmSettings> settings) : IWorkshopModSourceFactory
{
    /// <inheritdoc />
    public IModSource Create(ulong id, string downloadFolder, WorkshopItemDetails? details)
    {
        var current = settings.CurrentValue;
        var title = details?.Title?.Trim() ?? string.Empty;
        var idText = id.ToString(CultureInfo.InvariantCulture);
        var cleanTitle = sanitizer.TruncateTitle(sanitizer.Sanitize(title));
        var folder = current.ModFolderNaming == ModFolderNaming.IdOnly || cleanTitle.Length == 0
            ? idText
            : $"{idText} {cleanTitle}";
        return new WorkshopItemSource(
            fileSystem,
            id,
            downloadFolder,
            title,
            details?.TimeUpdated,
            folder,
            current.SteamCmdFolder);
    }
}