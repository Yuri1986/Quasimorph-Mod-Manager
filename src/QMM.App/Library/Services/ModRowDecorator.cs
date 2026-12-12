using QMM.App.Library.Abstractions;
using QMM.App.Library.Models;
using QMM.App.Library.ViewModels;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IModRowDecorator" /> over <see cref="IModStatusResolver" />, <see cref="IModProblemDetector" />, the
/// last update check (<see cref="IModUpdateStatusCache" />) and <see cref="IModStateFormatter" />. A load failure's
/// folder is matched to a row ignoring case on every OS, because the game's Player.log may spell it in another case.
/// </summary>
public sealed class ModRowDecorator : IModRowDecorator
{
    private readonly IModStatusResolver _statusResolver;
    private readonly IModProblemDetector _problemDetector;
    private readonly IModUpdateStatusCache _updateStatuses;
    private readonly IModStateFormatter _formatter;

    public ModRowDecorator(
        IModStatusResolver statusResolver,
        IModProblemDetector problemDetector,
        IModUpdateStatusCache updateStatuses,
        IModStateFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(statusResolver);
        ArgumentNullException.ThrowIfNull(problemDetector);
        ArgumentNullException.ThrowIfNull(updateStatuses);
        ArgumentNullException.ThrowIfNull(formatter);
        _statusResolver = statusResolver;
        _problemDetector = problemDetector;
        _updateStatuses = updateStatuses;
        _formatter = formatter;
    }

    /// <inheritdoc />
    public void Decorate(IReadOnlyCollection<ModRowViewModel> rows, ModRowDecoration decoration)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(decoration);

        var position = decoration.ActiveNames.Select((name, index) => (name, index))
            .ToDictionary(item => item.name, item => item.index + 1, StringComparer.Ordinal);
        var loadFailures = decoration.LoadFailures;
        foreach (var row in rows)
        {
            var status = _statusResolver.Resolve(row.Mod, decoration.Staged);
            var place = row.Mod.UniqueModName is { } name && position.TryGetValue(name, out var found) ? found : (int?)null;
            var version = _formatter.FormatVersion(row.Mod, status, _updateStatuses.Get(row.Folder));
            row.SetLoadState(place is not null, place, status, _formatter.FormatStatus(status), version);
            var failure = loadFailures?.Failures.FirstOrDefault(item => IsSameFolder(item.Folder, row.Folder));
            row.SetLoadFailure(failure is null ? null : _formatter.FormatLoadFailure(failure, loadFailures!.LoggedAt));
            row.SetBanWarning(
                row.Mod.Source is WorkshopModSource && _updateStatuses.Get(row.Folder) is { Kind: RemoteModVersionKind.Banned } ban
                    ? _formatter.FormatBan(ban.BanReason)
                    : null);
        }

        SetProblems(rows, decoration);
    }

    // The scan's problems, re-checked against the staged load order (a missing dependency depends on who is active).
    private void SetProblems(IReadOnlyCollection<ModRowViewModel> rows, ModRowDecoration decoration)
    {
        var problems = decoration.Staged is { } staged
            ? _problemDetector.Detect(decoration.InstalledMods, staged)
            : decoration.ScanProblems;
        foreach (var row in rows)
        {
            var mine = problems.Where(problem => problem.Folders.Contains(row.Folder, StringComparer.Ordinal)).ToList();
            row.SetProblems(
                mine.Count == 0 ? null : string.Join("\n", mine.Select(_formatter.FormatProblem)),
                mine.Any(problem => problem.Kind == ModProblemKind.DuplicateUniqueModName));
        }
    }

    // A deliberate exception to IAppDataLocation.PathComparison: this matches a Player.log folder name to a row, and
    // the game writes Player.log as a Windows program (also under Wine or Proton), so it may spell a folder in another
    // case than the folder on disk, on every OS (like PlayerLogParser, which lists such a folder once).
    private static bool IsSameFolder(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}