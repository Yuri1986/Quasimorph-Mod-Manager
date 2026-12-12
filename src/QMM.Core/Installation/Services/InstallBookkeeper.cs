using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.Storage.Exceptions;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;

namespace QMM.Core.Installation.Services;

/// <summary>
/// <see cref="IInstallBookkeeper" />: each step runs even when an earlier one failed, with
/// <see cref="CancellationToken.None" />, and each failure is logged once, here, and becomes a warning.
/// </summary>
public sealed class InstallBookkeeper : IInstallBookkeeper
{
    private readonly IFileSystem _fileSystem;
    private readonly IModStateStore _stateStore;
    private readonly ITrash _trash;
    private readonly IModPrefsStore _modPrefs;
    private readonly ILogger<InstallBookkeeper> _logger;

    public InstallBookkeeper(
        IFileSystem fileSystem,
        IModStateStore stateStore,
        ITrash trash,
        IModPrefsStore modPrefs,
        ILogger<InstallBookkeeper> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(trash);
        ArgumentNullException.ThrowIfNull(modPrefs);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _stateStore = stateStore;
        _trash = trash;
        _modPrefs = modPrefs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<InstallBookkeeping> RecordAsync(
        string modsFolder,
        ModStateEntry entry,
        TargetFolderReason reason,
        IReadOnlyList<string> foldersToReplace)
    {
        ArgumentNullException.ThrowIfNull(modsFolder);
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(foldersToReplace);
        var warnings = new List<string>();
        var recorded = await RecordStateAsync(entry, warnings).ConfigureAwait(false);
        var replaced = await TrashReplacedAsync(modsFolder, foldersToReplace, warnings).ConfigureAwait(false);
        var addedToOrder = await AppendToOrderAsync(entry.UniqueModName, entry.Title, reason, warnings).ConfigureAwait(false);
        return new InstallBookkeeping(recorded, replaced, addedToOrder, warnings);
    }

    private async Task<bool> RecordStateAsync(ModStateEntry entry, List<string> warnings)
    {
        try
        {
            await _stateStore.SetAsync(entry, CancellationToken.None).ConfigureAwait(false);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonFileException)
        {
            _logger.LogError(exception, "Couldn't record {ModFolder} in state.json", entry.Folder);
            warnings.Add($"{entry.Title} is installed, but QMM couldn't record it: {exception.Message}");
            return false;
        }
    }

    private async Task<List<string>> TrashReplacedAsync(
        string modsFolder,
        IReadOnlyList<string> foldersToReplace,
        List<string> warnings)
    {
        var replaced = new List<string>();
        foreach (var folder in foldersToReplace)
        {
            try
            {
                await _trash.MoveToTrashAsync(_fileSystem.Path.Combine(modsFolder, folder), CancellationToken.None).ConfigureAwait(false);
                await _stateStore.RemoveAsync(folder, CancellationToken.None).ConfigureAwait(false);
                replaced.Add(folder);
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Replaced {ModFolder}: sent it to the trash", folder);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                or TrashFailedException or JsonFileException)
            {
                _logger.LogError(exception, "Couldn't trash the replaced folder {ModFolder}", folder);
                warnings.Add($"Couldn't send the replaced folder {folder} to the trash: {exception.Message}");
            }
        }

        return replaced;
    }

    private async Task<bool> AppendToOrderAsync(
        string uniqueModName,
        string title,
        TargetFolderReason reason,
        List<string> warnings)
    {
        try
        {
            // A new mod joins the load order inactive (issue #133): the game never loads it before the user activates
            // it. A mod already in Order (a reinstall) keeps its place and its state, and an update or sync of a folder
            // already there that brings a new UniqueModName joins active, as the folder's mod was loaded before. A
            // reinstall in place by the new folder's name (install path step 3.3) is treated like a new folder: its
            // name is normally in Order already.
            var inactive = reason is TargetFolderReason.New or TargetFolderReason.ReinstalledInPlace;
            var update = await _modPrefs.UpdateAsync(
                prefs => prefs.Order.Contains(uniqueModName, StringComparer.Ordinal)
                    ? prefs
                    : prefs with
                    {
                        Order = [.. prefs.Order, uniqueModName],
                        Disabled = !inactive || prefs.Disabled.Contains(uniqueModName, StringComparer.Ordinal)
                            ? prefs.Disabled
                            : [.. prefs.Disabled, uniqueModName],
                    },
                CancellationToken.None).ConfigureAwait(false);
            if (!update.IsConfigured)
            {
                _logger.LogWarning(
                    "{UniqueModName} isn't in the game's load order: the Game data folder isn't set",
                    uniqueModName);
                warnings.Add(
                    $"{title} isn't in the game's load order because the Game data folder isn't set. Set it in Settings.");
            }

            return update.IsConfigured;
        }
        catch (Exception exception) when (exception is ModPrefsUnreadableException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't add {UniqueModName} to the load order", uniqueModName);
            warnings.Add($"{title} isn't in the game's load order: {exception.Message}");
            return false;
        }
    }
}