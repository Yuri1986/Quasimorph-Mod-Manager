using System.Globalization;
using System.IO.Abstractions;

using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Abstractions;
using QMM.Core.ModBackups.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Workshop.Services;

namespace QMM.Core.ModBackups.Services;

/// <summary>
/// <see cref="IModSourceRestorer" /> for Workshop mods: a <see cref="WorkshopItemSource" /> with the recorded Workshop
/// ID and pin, title and update baseline, the recorded folder name for a new install, and nothing to clean up.
/// </summary>
public sealed class WorkshopSourceRestorer : IModSourceRestorer
{
    private readonly IFileSystem _fileSystem;
    private readonly IPathContainment _containment;
    private readonly IFolderNameSanitizer _sanitizer;

    public WorkshopSourceRestorer(IFileSystem fileSystem, IPathContainment containment, IFolderNameSanitizer sanitizer)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(containment);
        ArgumentNullException.ThrowIfNull(sanitizer);
        _fileSystem = fileSystem;
        _containment = containment;
        _sanitizer = sanitizer;
    }

    /// <inheritdoc />
    public bool Handles(ModBackupEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Source is WorkshopModSource;
    }

    /// <inheritdoc />
    public IModSource? Restore(FoundModRoot root, ModBackupEntry entry)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(entry);

        var workshop = (WorkshopModSource)entry.Source;
        var name = _sanitizer.Sanitize(entry.Folder);
        return new WorkshopItemSource(
            _fileSystem,
            _containment,
            workshop,
            root.Path,
            entry.Title ?? string.Empty,
            entry.TimeUpdated,
            string.IsNullOrWhiteSpace(name) ? workshop.WorkshopId.ToString(CultureInfo.InvariantCulture) : name,
            steamCmdFolder: null);
    }
}