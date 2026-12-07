using System.Globalization;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Library.Abstractions;
using QMM.App.ModUpdates.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Operations.Abstractions;

namespace QMM.App.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdateRun" /> on <see cref="IModUpdater" />, with each mod being updated shown as a tile of the
/// download strip (<see cref="IUpdateStrip" />). Holds no state.
/// </summary>
public sealed class ModUpdateRun : IModUpdateRun
{
    /// <summary>
    /// The title of the summary shown when updates failed or the installer has warnings.
    /// </summary>
    public const string UpdateSummaryTitle = "Mod updates finished";

    private readonly IOperationTracker _tracker;
    private readonly IModUpdater _updater;
    private readonly IUpdateStrip _strip;
    private readonly IBatchResultReporter _reporter;
    private readonly ILibraryRefreshRequests _libraryRefresh;

    public ModUpdateRun(
        IOperationTracker tracker,
        IModUpdater updater,
        IUpdateStrip strip,
        IBatchResultReporter reporter,
        ILibraryRefreshRequests libraryRefresh)
    {
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(updater);
        ArgumentNullException.ThrowIfNull(strip);
        ArgumentNullException.ThrowIfNull(reporter);
        ArgumentNullException.ThrowIfNull(libraryRefresh);
        _tracker = tracker;
        _updater = updater;
        _strip = strip;
        _reporter = reporter;
        _libraryRefresh = libraryRefresh;
    }

    /// <inheritdoc />
    public async Task RunAsync(
        IReadOnlyList<InstalledMod> mods,
        string activity,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mods);
        ModUpdateResult result;
        try
        {
            using (_tracker.Begin(activity))
            {
                result = await _updater.UpdateAsync(mods, progress, _strip, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // The mods updated before the cancellation are in their folders already: show their new versions.
            _libraryRefresh.Request();
            throw;
        }
        finally
        {
            progress?.Report(string.Empty);
            _strip.Clear();
        }

        if (result.Updated.Count > 0)
        {
            _libraryRefresh.Request();
        }

        await ReportAsync(result);
    }

    private Task ReportAsync(ModUpdateResult result) =>
        _reporter.ReportAsync(new BatchReport(
            result.Updated.Count,
            string.Create(
                CultureInfo.CurrentCulture,
                $"Updated {result.Updated.Count} of {result.Updated.Count + result.Failures.Count + result.Cancelled.Count} mods. These failed and keep their old version:"),
            "Mod update failed",
            UpdateSummaryTitle,
            [.. result.Failures.Select(failure => new BatchFailure(failure.Title, failure.Error))],
            result.Warnings));
}