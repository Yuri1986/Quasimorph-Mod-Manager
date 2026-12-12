using Microsoft.Extensions.Logging;

using QMM.Core.Installation.Models;

namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// What one update run has done so far: each source kind's updater reports its tiles and records their outcomes here,
/// and the run turns them into its <see cref="ModUpdateResult" />. Created by the updater for one run.
/// </summary>
public sealed class ModUpdateRunState
{
    private readonly IProgress<ModUpdateItemProgress>? _items;
    private readonly ILogger _logger;
    private readonly List<string> _updated = [];
    private readonly List<InstallFailure> _failures = [];
    private readonly List<string> _cancelled = [];
    private readonly List<string> _warnings = [];

    /// <summary>
    /// Creates an empty run.
    /// </summary>
    /// <param name="items">Gets each tile's stage; <see langword="null" /> when nobody shows them.</param>
    /// <param name="logger">Logs each tile's outcome, under the updater's category.</param>
    public ModUpdateRunState(IProgress<ModUpdateItemProgress>? items, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _items = items;
        _logger = logger;
    }

    /// <summary>
    /// Reports <paramref name="item" /> at <paramref name="stage" />.
    /// </summary>
    public void Report(ModUpdateItem item, ModUpdateItemStage stage, string? error = null) =>
        _items?.Report(new ModUpdateItemProgress(item.Key, item.Title, item.Kind, stage, error));

    /// <summary>
    /// Counts <paramref name="title" /> as updated without reporting a tile: the mods a group updated before it failed.
    /// </summary>
    public void CountUpdated(string title) => _updated.Add(title);

    /// <summary>
    /// Records the outcome of <paramref name="item" />'s install.
    /// </summary>
    public void Record(
        ModUpdateItem item,
        InstallOutcomeStatus status,
        string? error,
        IReadOnlyList<string> warnings)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(warnings);

        _warnings.AddRange(warnings);
        switch (status)
        {
            case InstallOutcomeStatus.Installed:
                _updated.Add(item.Title);
                Report(item, ModUpdateItemStage.Updated);
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Updated {Mod}", item.Title);
                }

                break;
            case InstallOutcomeStatus.Cancelled:
                _cancelled.Add(item.Title);
                Report(item, ModUpdateItemStage.Cancelled);
                break;
            default:
                // The Workshop and GitHub installers logged the failure where it happened.
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Couldn't update {Mod}: {Error}", item.Title, error);
                }

                RecordFailure(item, error ?? string.Empty);
                break;
        }
    }

    /// <summary>
    /// Records that <paramref name="item" /> couldn't be updated before its install started, and logs why.
    /// </summary>
    public void Fail(ModUpdateItem item, string error)
    {
        ArgumentNullException.ThrowIfNull(item);
        _logger.LogWarning("Couldn't update {Mod}: {Error}", item.Title, error);
        RecordFailure(item, error);
    }

    /// <summary>
    /// The result of the run so far.
    /// </summary>
    public ModUpdateResult ToResult() => new(_updated, _failures, _cancelled, _warnings);

    private void RecordFailure(ModUpdateItem item, string error)
    {
        _failures.Add(new InstallFailure(item.Title, error));
        Report(item, ModUpdateItemStage.Failed, error);
    }
}