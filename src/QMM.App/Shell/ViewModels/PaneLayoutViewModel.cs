using Microsoft.Extensions.Logging;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Exceptions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The main window's pane proportions (spec "Library view", resizable panes): the details panel against the two lists,
/// and the Inactive list against the Active list. Read from and written to <c>paneLayout</c> in <c>settings.json</c>.
/// A file that can't be read or written keeps the defaults or the dragged sizes for this run.
/// </summary>
public sealed class PaneLayoutViewModel
{
    /// <summary>
    /// The details panel's share when nothing is saved: about 340 pixels of the default 1280-pixel window.
    /// </summary>
    public const double DefaultDetailsShare = 0.27;

    /// <summary>
    /// The Inactive list's share when nothing is saved: the Active list is a little wider.
    /// </summary>
    public const double DefaultInactiveShare = 0.46;

    /// <summary>
    /// The smallest share a pane can be saved with; anything outside <see cref="MinShare" /> to
    /// <c>1 - MinShare</c> falls back to the default.
    /// </summary>
    public const double MinShare = 0.05;

    // Shares closer than this count as unchanged, so a click on a splitter doesn't write the file.
    private const double Tolerance = 0.0005;

    private readonly ISettingsStore _settings;
    private readonly ILogger<PaneLayoutViewModel> _logger;

    public PaneLayoutViewModel(ISettingsStore settings, ILogger<PaneLayoutViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _logger = logger;
    }

    /// <summary>
    /// The details panel's share of the details panel and the lists together.
    /// </summary>
    public double DetailsShare { get; private set; } = DefaultDetailsShare;

    /// <summary>
    /// The Inactive list's share of the two lists together.
    /// </summary>
    public double InactiveShare { get; private set; } = DefaultInactiveShare;

    /// <summary>
    /// Reads the saved shares. A missing, unreadable or out-of-range value keeps its default.
    /// </summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var layout = (await _settings.LoadAsync(cancellationToken)).PaneLayout;
            DetailsShare = Valid(layout?.DetailsShare) ?? DefaultDetailsShare;
            InactiveShare = Valid(layout?.InactiveShare) ?? DefaultInactiveShare;
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read the saved pane sizes; using the defaults");
        }
    }

    /// <summary>
    /// Remembers the pane widths after the user dragged a splitter, as shares, and saves them when they changed. Widths
    /// that are zero or negative (a pane not laid out yet) leave that share unchanged.
    /// </summary>
    public async Task RememberAsync(
        double detailsWidth,
        double listsWidth,
        double inactiveWidth,
        double activeWidth,
        CancellationToken cancellationToken = default)
    {
        var details = Share(detailsWidth, listsWidth) ?? DetailsShare;
        var inactive = Share(inactiveWidth, activeWidth) ?? InactiveShare;
        if (Math.Abs(details - DetailsShare) < Tolerance && Math.Abs(inactive - InactiveShare) < Tolerance)
        {
            return;
        }

        DetailsShare = details;
        InactiveShare = inactive;
        try
        {
            await _settings.UpdateAsync(
                file => file with { PaneLayout = new PaneLayout { DetailsShare = details, InactiveShare = inactive } },
                cancellationToken);
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Saved the pane sizes: details {DetailsShare:0.000}, Inactive list {InactiveShare:0.000}", details, inactive);
            }
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't save the pane sizes");
        }
    }

    private static double? Share(double first, double second) =>
        first > 0 && second > 0 ? Valid(Math.Round(first / (first + second), 4)) : null;

    private static double? Valid(double? share) =>
        share is { } value && double.IsFinite(value) && value >= MinShare && value <= 1 - MinShare ? value : null;
}