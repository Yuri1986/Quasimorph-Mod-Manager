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
/// <see cref="IModInstaller" />: runs the install path's steps in order and delegates each to its own service; the
/// steps that only read and decide come from <see cref="IInstallPlanner" />. Once the new folder is in place the
/// install counts as done: the bookkeeping that follows (state, replaced folders, <c>Order</c>, the source's clean-up)
/// is not cancelled, and its failures become warnings.
/// </summary>
public sealed class ModInstaller : IModInstaller
{
    private readonly IFileSystem _fileSystem;
    private readonly IClock _clock;
    private readonly IInstallPlanner _planner;
    private readonly IDuplicateResolver _duplicateResolver;
    private readonly IModFolderSwapper _swapper;
    private readonly IInstallBookkeeper _bookkeeper;
    private readonly IModDependencyChecker _dependencyChecker;
    private readonly ILogger<ModInstaller> _logger;

    public ModInstaller(
        IFileSystem fileSystem,
        IClock clock,
        IInstallPlanner planner,
        IDuplicateResolver duplicateResolver,
        IModFolderSwapper swapper,
        IInstallBookkeeper bookkeeper,
        IModDependencyChecker dependencyChecker,
        ILogger<ModInstaller> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(planner);
        ArgumentNullException.ThrowIfNull(duplicateResolver);
        ArgumentNullException.ThrowIfNull(swapper);
        ArgumentNullException.ThrowIfNull(bookkeeper);
        ArgumentNullException.ThrowIfNull(dependencyChecker);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _clock = clock;
        _planner = planner;
        _duplicateResolver = duplicateResolver;
        _swapper = swapper;
        _bookkeeper = bookkeeper;
        _dependencyChecker = dependencyChecker;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModInstallResult> InstallAsync(IModSource source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        // Steps 1 to 4: the mods folder, the mod root and its manifest, the target folder and the duplicates.
        var (modsFolder, root, title, target, mods, otherMods) =
            await _planner.PlanAsync(source, cancellationToken).ConfigureAwait(false);
        var manifest = root.Manifest;

        // Step 4: what to do with the duplicates.
        var others = otherMods.Select(mod => mod.Folder).ToList();
        var resolution = await ResolveDuplicatesAsync(
            source, manifest, title, target, otherMods, others, cancellationToken).ConfigureAwait(false);
        if (resolution == DuplicateResolution.Cancel)
        {
            LogCancelled(manifest.UniqueModName, others);
            return ModInstallResult.Cancelled(target.Folder, manifest.UniqueModName);
        }

        // Step 5: the safe swap, keeping user files.
        var swap = await SwapAsync(root.Path, modsFolder, target.Folder, title, cancellationToken).ConfigureAwait(false);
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
            bookkeeping.ReplacedFolders,
            bookkeeping.AddedToLoadOrder,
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

    // Asks what to do only when there are duplicates; without any, both stay (there is nothing to replace).
    private async Task<DuplicateResolution> ResolveDuplicatesAsync(
        IModSource source,
        ModManifest manifest,
        string title,
        TargetFolder target,
        IReadOnlyList<InstalledMod> otherMods,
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