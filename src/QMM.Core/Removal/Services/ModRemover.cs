using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.Removal.Abstractions;
using QMM.Core.Removal.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Exceptions;
using QMM.Core.Trash.Abstractions;

namespace QMM.Core.Removal.Services;

/// <summary>
/// <see cref="IModRemover" />. The folder is trashed first; the state and <c>modprefs.json</c> follow, and their
/// failures become warnings because the mod is already gone. The folder is found by its exact name, else the way the
/// OS compares paths (<see cref="IAppDataLocation.PathComparison" />): on Linux, <c>mod</c> never removes <c>Mod</c>.
/// </summary>
public sealed class ModRemover : IModRemover
{
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IModsFolderResolver _modsFolderResolver;
    private readonly IModScanner _scanner;
    private readonly IModStateStore _stateStore;
    private readonly ITrash _trash;
    private readonly IModPrefsStore _modPrefs;
    private readonly IModUpdateStatusCache _updateStatuses;
    private readonly StringComparison _folderComparison;
    private readonly ILogger<ModRemover> _logger;

    public ModRemover(
        IOptionsMonitor<QmmSettings> settings,
        IModsFolderResolver modsFolderResolver,
        IModScanner scanner,
        IModStateStore stateStore,
        ITrash trash,
        IModPrefsStore modPrefs,
        IModUpdateStatusCache updateStatuses,
        IAppDataLocation location,
        ILogger<ModRemover> logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(modsFolderResolver);
        ArgumentNullException.ThrowIfNull(scanner);
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(trash);
        ArgumentNullException.ThrowIfNull(modPrefs);
        ArgumentNullException.ThrowIfNull(updateStatuses);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _modsFolderResolver = modsFolderResolver;
        _scanner = scanner;
        _stateStore = stateStore;
        _trash = trash;
        _modPrefs = modPrefs;
        _updateStatuses = updateStatuses;
        _folderComparison = location.PathComparison;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModRemovalResult> RemoveAsync(string folder, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        if (folder is "." or ".." || folder.IndexOfAny(['/', '\\']) >= 0)
        {
            throw new ArgumentException($"{folder} isn't a folder name.", nameof(folder));
        }

        var modsFolder = _modsFolderResolver.ResolveExisting(_settings.CurrentValue);
        var mods = await _scanner.ScanAsync(modsFolder, cancellationToken).ConfigureAwait(false);
        var mod = Find(mods, folder, modsFolder);

        cancellationToken.ThrowIfCancellationRequested();
        var trash = await _trash.MoveToTrashAsync(mod.FolderPath, cancellationToken).ConfigureAwait(false);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Removed {ModFolder}: sent it to {TrashDestination}", mod.Folder, trash.Destination);
        }

        // The folder is gone, so what the last update check found for it no longer applies.
        _updateStatuses.Remove(mod.Folder);
        var warnings = new List<string>();
        if (trash.Warning is not null)
        {
            warnings.Add(trash.Warning);
        }

        await ForgetStateAsync(mod, warnings).ConfigureAwait(false);
        var loadOrderUpdated = await RemoveFromLoadOrderAsync(mod, mods, warnings).ConfigureAwait(false);
        return new ModRemovalResult(mod.Folder, mod.UniqueModName, trash, loadOrderUpdated, warnings);
    }

    // By its exact name first, else the way the OS compares paths.
    private InstalledMod Find(IReadOnlyList<InstalledMod> mods, string folder, string modsFolder) =>
        mods.FirstOrDefault(candidate => string.Equals(candidate.Folder, folder, StringComparison.Ordinal))
        ?? mods.FirstOrDefault(candidate => string.Equals(candidate.Folder, folder, _folderComparison))
        ?? throw new DirectoryNotFoundException($"{folder} isn't in the mods folder {modsFolder}.");

    // The mod is already gone, so a failure here is a warning.
    private async Task ForgetStateAsync(InstalledMod mod, List<string> warnings)
    {
        try
        {
            await _stateStore.RemoveAsync(mod.Folder, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonFileException)
        {
            _logger.LogError(exception, "Couldn't remove {ModFolder} from state.json", mod.Folder);
            warnings.Add($"QMM couldn't forget {mod.Folder}: {exception.Message}");
        }
    }

    // The load order keeps a name another folder still provides. A failure here is a warning.
    private async Task<bool> RemoveFromLoadOrderAsync(InstalledMod mod, IReadOnlyList<InstalledMod> mods, List<string> warnings)
    {
        var name = mod.UniqueModName;
        var stillProvided = name is not null && mods.Any(other =>
            !ReferenceEquals(other, mod) && string.Equals(other.UniqueModName, name, StringComparison.Ordinal));
        if (name is null || stillProvided)
        {
            return false;
        }

        try
        {
            return await _modPrefs.UpdateAsync(
                prefs => prefs with
                {
                    Order = [.. prefs.Order.Where(entry => !string.Equals(entry, name, StringComparison.Ordinal))],
                    Disabled = [.. prefs.Disabled.Where(entry => !string.Equals(entry, name, StringComparison.Ordinal))],
                },
                CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is ModPrefsUnreadableException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't remove {UniqueModName} from the load order", name);
            warnings.Add($"{name} is still listed in the game's modprefs.json: {exception.Message}");
            return false;
        }
    }
}