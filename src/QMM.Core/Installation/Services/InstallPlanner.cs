using Microsoft.Extensions.Options;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.Installation.Services;

/// <summary>
/// <see cref="IInstallPlanner" />: steps 1 to 4 of the install path, up to the duplicate check's question. A read that
/// fails on the file system fails this install only, because nothing has changed yet. Folder names are compared the
/// way the OS compares paths (<see cref="IAppDataLocation.PathComparison" />), like the keys of <c>state.json</c>.
/// </summary>
public sealed class InstallPlanner : IInstallPlanner
{
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IModsFolderResolver _modsFolderResolver;
    private readonly IModRootLocator _rootLocator;
    private readonly IModScanner _scanner;
    private readonly IModStateStore _stateStore;
    private readonly ITargetFolderSelector _targetSelector;
    private readonly StringComparison _folderComparison;

    public InstallPlanner(
        IOptionsMonitor<QmmSettings> settings,
        IModsFolderResolver modsFolderResolver,
        IModRootLocator rootLocator,
        IModScanner scanner,
        IModStateStore stateStore,
        ITargetFolderSelector targetSelector,
        IAppDataLocation location)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(modsFolderResolver);
        ArgumentNullException.ThrowIfNull(rootLocator);
        ArgumentNullException.ThrowIfNull(scanner);
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(targetSelector);
        ArgumentNullException.ThrowIfNull(location);
        _settings = settings;
        _modsFolderResolver = modsFolderResolver;
        _rootLocator = rootLocator;
        _scanner = scanner;
        _stateStore = stateStore;
        _targetSelector = targetSelector;
        _folderComparison = location.PathComparison;
    }

    /// <inheritdoc />
    public async Task<InstallPlan> PlanAsync(IModSource source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        var modsFolder = ResolveModsFolder();

        // Step 2: the mod root and its manifest.
        var root = await ReadAsync(
            () => _rootLocator.LocateAsync(source.SourceFolder, cancellationToken),
            $"Couldn't read the mod in {source.SourceFolder}").ConfigureAwait(false);
        var manifest = root.Manifest;
        var title = string.IsNullOrWhiteSpace(source.Title) ? manifest.UniqueModName : source.Title;

        // Step 3: the target folder.
        var state = await LoadStateAsync(cancellationToken).ConfigureAwait(false);
        var mods = await ReadAsync(
            () => _scanner.ScanAsync(modsFolder, cancellationToken),
            $"Couldn't read the mods folder {modsFolder}").ConfigureAwait(false);
        var target = _targetSelector.Select(source, manifest, mods, state);

        // Step 4: the duplicate check's other folders.
        var otherMods = FindDuplicates(mods, manifest.UniqueModName, target.Folder);
        return new InstallPlan(modsFolder, root, title, target, mods, otherMods);
    }

    // Step 1: the mods folder must exist.
    private string ResolveModsFolder()
    {
        try
        {
            return _modsFolderResolver.ResolveExisting(_settings.CurrentValue);
        }
        catch (DirectoryNotFoundException exception)
        {
            throw new ModInstallException(exception.Message, exception);
        }
    }

    private async Task<IReadOnlyDictionary<string, ModStateEntry>> LoadStateAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await ReadAsync(() => _stateStore.LoadAsync(cancellationToken), "Couldn't read state.json").ConfigureAwait(false);
        }
        catch (JsonFileVersionTooNewException exception)
        {
            throw new ModInstallException(exception.Message, exception);
        }
    }

    // A read before the swap that fails on the file system fails this install only (nothing has changed yet), so a
    // run of several mods goes on with the next one.
    private static async Task<T> ReadAsync<T>(Func<Task<T>> read, string failure)
    {
        try
        {
            return await read().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ModInstallException($"{failure}: {exception.Message}", exception);
        }
    }

    // Other folders with the same UniqueModName.
    private List<InstalledMod> FindDuplicates(
        IReadOnlyList<InstalledMod> mods,
        string uniqueModName,
        string targetFolder) =>
        [.. mods.Where(mod => !string.Equals(mod.Folder, targetFolder, _folderComparison)
            && string.Equals(mod.UniqueModName, uniqueModName, StringComparison.Ordinal))];
}