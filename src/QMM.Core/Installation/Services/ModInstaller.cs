using System.IO.Abstractions;

using Microsoft.Extensions.Logging;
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
using QMM.Core.Time.Abstractions;

namespace QMM.Core.Installation.Services;

/// <summary>
/// <see cref="IModInstaller" />: runs the install path's steps in order and delegates each to its own service. Once
/// the new folder is in place the install counts as done: the bookkeeping that follows (state, replaced folders,
/// <c>Order</c>, the source's clean-up) is not cancelled, and its failures become warnings. Folder names are compared
/// the way the OS compares paths (<see cref="IAppDataLocation.PathComparison" />), like the keys of <c>state.json</c>.
/// </summary>
public sealed class ModInstaller : IModInstaller
{
    private readonly IFileSystem _fileSystem;
    private readonly IClock _clock;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IModsFolderResolver _modsFolderResolver;
    private readonly IModRootLocator _rootLocator;
    private readonly IModScanner _scanner;
    private readonly IModStateStore _stateStore;
    private readonly ITargetFolderSelector _targetSelector;
    private readonly IDuplicateResolver _duplicateResolver;
    private readonly IModFolderSwapper _swapper;
    private readonly IInstallBookkeeper _bookkeeper;
    private readonly IModDependencyChecker _dependencyChecker;
    private readonly StringComparison _folderComparison;
    private readonly ILogger<ModInstaller> _logger;

    public ModInstaller(
        IFileSystem fileSystem,
        IClock clock,
        IOptionsMonitor<QmmSettings> settings,
        IModsFolderResolver modsFolderResolver,
        IModRootLocator rootLocator,
        IModScanner scanner,
        IModStateStore stateStore,
        ITargetFolderSelector targetSelector,
        IDuplicateResolver duplicateResolver,
        IModFolderSwapper swapper,
        IInstallBookkeeper bookkeeper,
        IModDependencyChecker dependencyChecker,
        IAppDataLocation location,
        ILogger<ModInstaller> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(modsFolderResolver);
        ArgumentNullException.ThrowIfNull(rootLocator);
        ArgumentNullException.ThrowIfNull(scanner);
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(targetSelector);
        ArgumentNullException.ThrowIfNull(duplicateResolver);
        ArgumentNullException.ThrowIfNull(swapper);
        ArgumentNullException.ThrowIfNull(bookkeeper);
        ArgumentNullException.ThrowIfNull(dependencyChecker);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _clock = clock;
        _settings = settings;
        _modsFolderResolver = modsFolderResolver;
        _rootLocator = rootLocator;
        _scanner = scanner;
        _stateStore = stateStore;
        _targetSelector = targetSelector;
        _duplicateResolver = duplicateResolver;
        _swapper = swapper;
        _bookkeeper = bookkeeper;
        _dependencyChecker = dependencyChecker;
        _folderComparison = location.PathComparison;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModInstallResult> InstallAsync(IModSource source, CancellationToken cancellationToken = default)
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

        // Step 4: the duplicate check.
        var otherMods = FindDuplicates(mods, manifest.UniqueModName, target.Folder);
        var others = otherMods.Select(mod => mod.Folder).ToList();
        var resolution = await ResolveDuplicatesAsync(
            source, manifest, title, target, otherMods, others, cancellationToken).ConfigureAwait(false);
        if (resolution == DuplicateResolution.Cancel)
        {
            LogCancelled(manifest.UniqueModName, others);
            return ModInstallResult.Cancelled(target.Folder, manifest.UniqueModName, target.Reason);
        }

        // Step 5: the safe swap, keeping user files.
        var swap = await SwapAsync(root.Path, modsFolder, target.Folder, title, cancellationToken).ConfigureAwait(false);
        var restored = swap.RestoredUserFiles;

        var warnings = new List<string>();
        if (swap.UserFilesError is { } userFilesError)
        {
            warnings.Add(
                $"{title} is installed, but QMM couldn't bring back your files from the previous version: {userFilesError} The previous version goes to the trash, so you can copy them from there.");
        }

        // Steps 6 and 7: state, replaced folders and the load order.
        var bookkeeping = await _bookkeeper.RecordAsync(
            modsFolder,
            new ModStateEntry(target.Folder, title, manifest.UniqueModName, source.Source, source.TimeUpdated, _clock.UtcNow),
            target.Reason,
            resolution == DuplicateResolution.Replace ? others : []).ConfigureAwait(false);
        warnings.AddRange(bookkeeping.Warnings);

        // Step 8: dependencies.
        var missing = _dependencyChecker.FindMissing(manifest, mods, bookkeeping.ReplacedFolders);
        WarnAboutMissing(title, missing, warnings);

        // Step 9: the source's clean-up, only once the state is recorded.
        if (bookkeeping.Recorded)
        {
            await CleanUpSourceAsync(source).ConfigureAwait(false);
        }

        LogInstalled(manifest.UniqueModName, target);
        return new ModInstallResult(
            ModInstallStatus.Installed,
            target.Folder,
            manifest.UniqueModName,
            target.Reason,
            restored,
            bookkeeping.ReplacedFolders,
            bookkeeping.AddedToLoadOrder,
            missing,
            warnings);
    }

    private void LogCancelled(string uniqueModName, List<string> others)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Cancelled installing {UniqueModName}: it duplicates {OtherFolders}", uniqueModName, others);
        }
    }

    private void WarnAboutMissing(string title, IReadOnlyList<string> missing, List<string> warnings)
    {
        if (missing.Count > 0)
        {
            var missingList = string.Join(", ", missing);
            _logger.LogWarning("{Mod} needs mods that aren't installed: {MissingMods}", title, missingList);
            warnings.Add($"{title} needs mods that aren't installed: {missingList}.");
        }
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

    // Asks what to do only when there are duplicates; without any, both stay (there is nothing to replace).
    private async Task<DuplicateResolution> ResolveDuplicatesAsync(
        IModSource source,
        ModManifest manifest,
        string title,
        TargetFolder target,
        List<InstalledMod> otherMods,
        List<string> otherFolders,
        CancellationToken cancellationToken)
    {
        if (otherMods.Count == 0)
        {
            return DuplicateResolution.KeepBoth;
        }

        var conflict = new DuplicateConflict(
            manifest.UniqueModName,
            title,
            source.Source,
            target.Folder,
            otherFolders,
            source.Source.IsUpdatable
                ? []
                : [.. otherMods.Where(mod => mod.Source.IsUpdatable).Select(mod => mod.Folder)]);
        return await _duplicateResolver.ResolveAsync(conflict, cancellationToken).ConfigureAwait(false);
    }

    private async Task<ModFolderSwapResult> SwapAsync(
        string rootPath,
        string modsFolder,
        string targetFolder,
        string title,
        CancellationToken cancellationToken)
    {
        var targetPath = _fileSystem.Path.Combine(modsFolder, targetFolder);
        try
        {
            return await _swapper.SwapAsync(rootPath, targetPath, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ModInstallException($"Couldn't install {title} into {targetPath}: {exception.Message}", exception);
        }
    }

    // Each warning was logged where it was added, so they aren't logged again here.
    private void LogInstalled(string uniqueModName, TargetFolder target)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Installed {UniqueModName} into {ModFolder} ({TargetReason})",
                uniqueModName,
                target.Folder,
                target.Reason);
        }
    }

    private async Task CleanUpSourceAsync(IModSource source)
    {
        try
        {
            await source.CleanUpAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't clean up the downloaded copy in {SourceFolder}", source.SourceFolder);
        }
    }
}