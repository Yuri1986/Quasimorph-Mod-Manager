
using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdateChecker" />: asks each source kind's <see cref="IModSourceUpdateChecker" /> in turn (Workshop,
/// then GitHub), then compares the versions they found through <see cref="IModVersionComparer" />.
/// </summary>
public sealed class ModUpdateChecker : IModUpdateChecker
{
    private readonly IReadOnlyList<IModSourceUpdateChecker> _checkers;
    private readonly IModVersionComparer _comparer;
    private readonly IAppDataLocation _location;
    private readonly ILogger<ModUpdateChecker> _logger;

    public ModUpdateChecker(
        IEnumerable<IModSourceUpdateChecker> checkers,
        IModVersionComparer comparer,
        IAppDataLocation location,
        ILogger<ModUpdateChecker> logger)
    {
        ArgumentNullException.ThrowIfNull(checkers);
        ArgumentNullException.ThrowIfNull(comparer);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);
        _checkers = [.. checkers];
        _comparer = comparer;
        _location = location;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModUpdateCheckResult> CheckAsync(
        IReadOnlyList<InstalledMod> mods,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);

        // Keyed by folder name, so compared like every other folder path on this OS.
        var state = new ModUpdateCheckState(StringComparer.FromComparison(_location.PathComparison));
        foreach (var checker in _checkers)
        {
            await checker.CheckAsync(mods, state, cancellationToken).ConfigureAwait(false);
        }

        var updates = new List<ModUpdateCandidate>();
        foreach (var mod in mods)
        {
            if (state.TryGetVersion(mod.Folder, out var remote) && _comparer.IsOutdated(mod, remote))
            {
                updates.Add(new ModUpdateCandidate(mod, mod.DisplayTitle(state.TitleOf(mod.Folder)), remote));
            }
        }

        var result = state.ToResult(updates);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Checked {CheckedCount} mods for updates: {UpdateCount} outdated, {ErrorCount} sources couldn't be asked",
                result.Versions.Count,
                updates.Count,
                result.Errors.Count);
        }

        return result;
    }
}