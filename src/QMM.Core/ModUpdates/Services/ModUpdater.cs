using Microsoft.Extensions.Logging;

using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdater" />: every source kind's <see cref="IModSourceUpdater" /> (Workshop, then GitHub) first
/// reports its tiles as waiting, then each updates its mods in turn. The tiles' outcomes are logged under this class.
/// </summary>
public sealed class ModUpdater : IModUpdater
{
    private readonly IReadOnlyList<IModSourceUpdater> _updaters;
    private readonly ILogger<ModUpdater> _logger;

    public ModUpdater(IEnumerable<IModSourceUpdater> updaters, ILogger<ModUpdater> logger)
    {
        ArgumentNullException.ThrowIfNull(updaters);
        ArgumentNullException.ThrowIfNull(logger);
        _updaters = [.. updaters];
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModUpdateResult> UpdateAsync(
        IReadOnlyList<InstalledMod> mods,
        IProgress<string>? progress = null,
        IProgress<ModUpdateItemProgress>? items = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);

        var run = new ModUpdateRunState(items, _logger);
        foreach (var updater in _updaters)
        {
            updater.ReportWaiting(mods, run);
        }

        foreach (var updater in _updaters)
        {
            await updater.UpdateAsync(mods, run, progress, cancellationToken).ConfigureAwait(false);
        }

        return run.ToResult();
    }
}