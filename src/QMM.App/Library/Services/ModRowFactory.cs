using QMM.App.Library.Abstractions;
using QMM.App.Library.ViewModels;
using QMM.App.ModBackups.Abstractions;
using QMM.App.ModUpdates.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Time.Abstractions;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IModRowFactory" /> over the label formatter, the mod update commands and the backup workflow. Its state
/// (the start of this run and the folders selected since) belongs to the one library that takes it, so it is
/// transient; it holds nothing to dispose.
/// </summary>
public sealed class ModRowFactory : IModRowFactory
{
    private readonly IModLabelFormatter _formatter;
    private readonly IModRowUpdates _updates;
    private readonly IModBackupWorkflow _backup;
    private readonly DateTimeOffset _sessionStart;
    private readonly HashSet<string> _seenFolders = new(StringComparer.Ordinal);

    public ModRowFactory(IModLabelFormatter formatter, IModRowUpdates updates, IModBackupWorkflow backup, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(backup);
        ArgumentNullException.ThrowIfNull(clock);
        _formatter = formatter;
        _updates = updates;
        _backup = backup;
        _sessionStart = clock.UtcNow;
    }

    /// <inheritdoc />
    public ModRowViewModel Create(InstalledMod mod, IModRowActions actions)
    {
        ArgumentNullException.ThrowIfNull(mod);
        ArgumentNullException.ThrowIfNull(actions);
        return new(
            mod,
            _formatter.FormatTitle(mod),
            _formatter.FormatSource(mod.Source),
            actions,
            _updates,
            _backup)
        {
            IsNew = mod.State?.InstalledAt >= _sessionStart && !_seenFolders.Contains(mod.Folder),
            AreUpdatesRunning = _updates.IsBusy,
        };
    }

    /// <inheritdoc />
    public void MarkSeen(ModRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        _seenFolders.Add(row.Folder);
        row.IsNew = false;
    }
}