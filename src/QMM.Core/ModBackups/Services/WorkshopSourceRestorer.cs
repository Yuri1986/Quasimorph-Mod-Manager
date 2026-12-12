using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Abstractions;
using QMM.Core.ModBackups.Models;
using QMM.Core.Workshop.Abstractions;

namespace QMM.Core.ModBackups.Services;

/// <summary>
/// <see cref="IModSourceRestorer" /> for Workshop mods: the source <see cref="IWorkshopModSourceFactory.Restore" />
/// makes with the recorded Workshop ID and pin, title, update baseline and folder name.
/// </summary>
public sealed class WorkshopSourceRestorer : IModSourceRestorer
{
    private readonly IWorkshopModSourceFactory _sources;

    public WorkshopSourceRestorer(IWorkshopModSourceFactory sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        _sources = sources;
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

        return _sources.Restore((WorkshopModSource)entry.Source, root.Path, entry.Title ?? string.Empty, entry.TimeUpdated, entry.Folder);
    }
}