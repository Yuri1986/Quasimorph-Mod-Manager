using System.Globalization;
using System.IO.Abstractions;

using Microsoft.Extensions.Options;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Models;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Workshop.Services;

/// <summary>
/// <see cref="IWorkshopModSourceFactory" />: names a new install <c>"&lt;id&gt; &lt;title&gt;"</c> (sanitized and cut to
/// 60 text elements), or <c>"&lt;id&gt;"</c> when the title is empty, the API call failed, or the "Mod folder naming"
/// setting asks for the ID only. A restored backup keeps its recorded folder name (sanitized), or <c>"&lt;id&gt;"</c>.
/// </summary>
public sealed class WorkshopModSourceFactory : IWorkshopModSourceFactory
{
    private readonly IFileSystem _fileSystem;
    private readonly IPathContainment _containment;
    private readonly IFolderNameSanitizer _sanitizer;
    private readonly IOptionsMonitor<QmmSettings> _settings;

    public WorkshopModSourceFactory(
        IFileSystem fileSystem,
        IPathContainment containment,
        IFolderNameSanitizer sanitizer,
        IOptionsMonitor<QmmSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(containment);
        ArgumentNullException.ThrowIfNull(sanitizer);
        ArgumentNullException.ThrowIfNull(settings);
        _fileSystem = fileSystem;
        _containment = containment;
        _sanitizer = sanitizer;
        _settings = settings;
    }

    /// <inheritdoc />
    public IModSource Create(ulong id, string downloadFolder, WorkshopItemDetails? details)
    {
        var current = _settings.CurrentValue;
        var title = details?.Title?.Trim() ?? string.Empty;
        var idText = id.ToString(CultureInfo.InvariantCulture);
        var cleanTitle = _sanitizer.TruncateTitle(_sanitizer.Sanitize(title));
        var folder = current.ModFolderNaming == ModFolderNaming.IdOnly || cleanTitle.Length == 0
            ? idText
            : $"{idText} {cleanTitle}";
        return new WorkshopItemSource(
            _fileSystem,
            _containment,
            new WorkshopModSource(id),
            downloadFolder,
            title,
            details?.TimeUpdated,
            folder,
            current.SteamCmdFolder);
    }

    /// <inheritdoc />
    public IModSource Restore(WorkshopModSource source, string stagedFolder, string title, DateTimeOffset? baseline, string recordedFolder)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(recordedFolder);

        var name = _sanitizer.Sanitize(recordedFolder);
        return new WorkshopItemSource(
            _fileSystem,
            _containment,
            source,
            stagedFolder,
            title,
            baseline,
            string.IsNullOrWhiteSpace(name) ? source.WorkshopId.ToString(CultureInfo.InvariantCulture) : name,
            steamCmdFolder: null);
    }
}