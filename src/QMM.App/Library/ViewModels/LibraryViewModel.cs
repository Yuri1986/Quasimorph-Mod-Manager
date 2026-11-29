using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Removal.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// The main window's library: the list of installed mods and the Problems panel, filled by a scan at startup and by
/// Refresh. Register it as a singleton (shared state, and it owns the rows' thumbnails).
/// </summary>
public sealed partial class LibraryViewModel : ObservableObject, IDisposable
{
    private const int ThumbnailWidth = 64;

    private readonly ILibraryLoader _loader;
    private readonly IModStatusResolver _statusResolver;
    private readonly IModDisplayFormatter _formatter;
    private readonly IThumbnailLoader _thumbnails;
    private readonly IOperationGuard _guard;
    private readonly IOperationPreflight _preflight;
    private readonly IOperationTracker _tracker;
    private readonly IModRemovalWorkflow _removal;
    private readonly IDialogService _dialogs;
    private readonly ILogger<LibraryViewModel> _logger;

    public LibraryViewModel(
        ILibraryLoader loader,
        IModStatusResolver statusResolver,
        IModDisplayFormatter formatter,
        IThumbnailLoader thumbnails,
        IOperationGuard guard,
        IOperationPreflight preflight,
        IOperationTracker tracker,
        IModRemovalWorkflow removal,
        IDialogService dialogs,
        ILogger<LibraryViewModel> logger)
    {
        _loader = loader;
        _statusResolver = statusResolver;
        _formatter = formatter;
        _thumbnails = thumbnails;
        _guard = guard;
        _preflight = preflight;
        _tracker = tracker;
        _removal = removal;
        _dialogs = dialogs;
        _logger = logger;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsScanning);
    }

    /// <summary>
    /// The installed mods, one per folder, sorted by folder name.
    /// </summary>
    public ObservableCollection<ModRowViewModel> Mods { get; } = [];

    /// <summary>
    /// The Problems panel's entries.
    /// </summary>
    public ObservableCollection<ModProblemViewModel> Problems { get; } = [];

    /// <summary>
    /// Whether a scan is running.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    public partial bool IsScanning { get; private set; }

    /// <summary>
    /// The Problems panel's header, with the number of problems.
    /// </summary>
    public string ProblemsHeader => Problems.Count == 0 ? "Problems" : $"Problems ({Problems.Count})";

    /// <summary>
    /// Whether the Problems panel has nothing to show.
    /// </summary>
    public bool HasNoProblems => Problems.Count == 0;

    /// <summary>
    /// Whether the list has no mods.
    /// </summary>
    public bool HasNoMods => Mods.Count == 0;

    /// <summary>
    /// Mods → Refresh: scans again, through the operation guard (the Scan operation).
    /// </summary>
    public IAsyncRelayCommand RefreshCommand { get; }

    /// <summary>
    /// The startup scan. Skipped silently when the Scan operation's settings are invalid, because the setup banner
    /// already says why. Call it on the UI thread.
    /// </summary>
    public async Task LoadOnStartupAsync(CancellationToken cancellationToken = default)
    {
        var check = await _preflight.CheckAsync(Operation.Scan, cancellationToken);
        if (!check.CanStart)
        {
            _logger.LogInformation("Skipped the startup scan: the mods folder settings are invalid");
            return;
        }

        await ScanAsync(cancellationToken);
    }

    /// <summary>
    /// Releases the rows' thumbnails.
    /// </summary>
    public void Dispose() => ClearMods();

    private async Task RefreshAsync()
    {
        if (await _guard.EnsureAsync(Operation.Scan) == GuardDecision.Proceed)
        {
            await ScanAsync(CancellationToken.None);
        }
    }

    // Removes the other copies one by one through the removal workflow, which guards, confirms and reports each.
    private async Task KeepAsync(ModProblem duplicate, string folderToKeep)
    {
        var toRemove = Mods
            .Where(row => duplicate.Folders.Contains(row.Folder, StringComparer.Ordinal) && row.Folder != folderToKeep)
            .Select(row => row.Mod)
            .ToList();
        var removed = 0;
        foreach (var mod in toRemove)
        {
            if (!await _removal.RemoveAsync(mod))
            {
                break;
            }

            removed++;
        }

        if (removed > 0)
        {
            await ScanAsync(CancellationToken.None);
        }
    }

    private async Task ScanAsync(CancellationToken cancellationToken)
    {
        if (IsScanning)
        {
            return;
        }

        IsScanning = true;
        try
        {
            LibrarySnapshot snapshot;
            using (_tracker.Begin("Scanning mods"))
            {
                snapshot = await _loader.LoadAsync(cancellationToken);
            }

            Show(snapshot);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Scanned the mods folder: {ModCount} mods, {ProblemCount} problems",
                    snapshot.Mods.Count,
                    snapshot.Problems.Count);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Couldn't scan the mods folder");
            await _dialogs.ShowErrorAsync("Can't scan the mods folder", exception.Message, ["Close"]);
        }
        finally
        {
            IsScanning = false;
        }
    }

    private void Show(LibrarySnapshot snapshot)
    {
        ClearMods();
        foreach (var mod in snapshot.Mods)
        {
            Mods.Add(CreateRow(mod, snapshot.LoadOrder));
        }

        Problems.Clear();
        foreach (var problem in snapshot.Problems)
        {
            Problems.Add(CreateProblem(problem));
        }

        OnPropertyChanged(nameof(HasNoMods));
        OnPropertyChanged(nameof(HasNoProblems));
        OnPropertyChanged(nameof(ProblemsHeader));
    }

    private ModRowViewModel CreateRow(InstalledMod mod, ModLoadOrder? loadOrder)
    {
        var status = _statusResolver.Resolve(mod, loadOrder);
        bool? enabled = null;
        int? position = null;
        if (loadOrder is not null && mod.UniqueModName is { } name)
        {
            enabled = !loadOrder.Disabled.Contains(name, StringComparer.Ordinal);
            var index = IndexOf(loadOrder.Order, name);
            position = index < 0 ? null : index + 1;
        }

        return new ModRowViewModel(
            mod,
            _formatter.FormatTitle(mod),
            _formatter.FormatSource(mod.Source),
            status,
            _formatter.FormatStatus(status),
            enabled,
            position,
            _thumbnails.Load(mod.ThumbnailPath, ThumbnailWidth));
    }

    private ModProblemViewModel CreateProblem(ModProblem problem)
    {
        IReadOnlyList<KeepOneOptionViewModel> options = problem.Kind == ModProblemKind.DuplicateUniqueModName
            ? [.. problem.Folders.Select(folder =>
                new KeepOneOptionViewModel(folder, new AsyncRelayCommand(() => KeepAsync(problem, folder))))]
            : [];
        return new ModProblemViewModel(problem, _formatter.FormatProblem(problem), options);
    }

    private void ClearMods()
    {
        foreach (var row in Mods)
        {
            row.Dispose();
        }

        Mods.Clear();
    }

    private static int IndexOf(IReadOnlyList<string> order, string name)
    {
        for (var index = 0; index < order.Count; index++)
        {
            if (string.Equals(order[index], name, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}