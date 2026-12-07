using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.App.Operations.Abstractions;
using QMM.App.Operations.ViewModels;
using QMM.App.Settings.Abstractions;
using QMM.App.Shell.ViewModels;
using QMM.App.Threading.Abstractions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Operations.Services;

/// <summary>
/// <see cref="ISetupStatusMonitor" /> that validates the required settings once per refresh and derives the banner and
/// every marker from that result. The validators touch the file system, so they run on the thread pool and the result
/// is shown through <see cref="IUiDispatcher" />; a refresh superseded by a later one shows nothing. Register it as a
/// singleton (it holds a change subscription).
/// </summary>
public sealed class SetupStatusMonitor : ISetupStatusMonitor, IDisposable
{
    private IDisposable? _subscription;
    private bool _watchesSettingsWindow;
    private int _generation;
    private bool _disposed;

    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IOperationPreflight _preflight;
    private readonly IOperationRequirementsCatalogue _catalogue;
    private readonly ISettingsValidationService _validation;
    private readonly SetupBannerViewModel _banner;
    private readonly OperationMarkersViewModel _markers;
    private readonly ISettingsWindowOpener _settingsWindow;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<SetupStatusMonitor> _logger;

    public SetupStatusMonitor(
        IOptionsMonitor<QmmSettings> settings,
        IOperationPreflight preflight,
        IOperationRequirementsCatalogue catalogue,
        ISettingsValidationService validation,
        SetupBannerViewModel banner,
        OperationMarkersViewModel markers,
        ISettingsWindowOpener settingsWindow,
        IUiDispatcher dispatcher,
        ILogger<SetupStatusMonitor> logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(preflight);
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(validation);
        ArgumentNullException.ThrowIfNull(banner);
        ArgumentNullException.ThrowIfNull(markers);
        ArgumentNullException.ThrowIfNull(settingsWindow);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _preflight = preflight;
        _catalogue = catalogue;
        _validation = validation;
        _banner = banner;
        _markers = markers;
        _settingsWindow = settingsWindow;
        _dispatcher = dispatcher;
        _logger = logger;
    }

    /// <summary>
    /// The latest refresh: completes once its result is shown (or it was superseded, failed or the monitor was disposed).
    /// It never faults. Not part of <see cref="ISetupStatusMonitor" />: it exists so tests can await a refresh.
    /// </summary>
    public Task Refreshed { get; private set; } = Task.CompletedTask;

    /// <inheritdoc />
    public void Start()
    {
        Refresh();
        _subscription ??= _settings.OnChange((_, _) => _dispatcher.Post(Refresh));
        if (!_watchesSettingsWindow)
        {
            _settingsWindow.Closed += OnSettingsWindowClosed;
            _watchesSettingsWindow = true;
        }
    }

    // Starts a refresh; called on the UI thread.
    private void Refresh()
    {
        if (!_disposed)
        {
            Refreshed = RefreshAsync(++_generation);
        }
    }

    private async Task RefreshAsync(int generation)
    {
        try
        {
            var invalid = await Task.Run(_preflight.CheckRequiredSettings);
            await _dispatcher.InvokeAsync(() =>
            {
                // A refresh still running at exit shows nothing: the banner and the markers may be gone.
                if (generation == _generation && !_disposed)
                {
                    Show(invalid);
                }

                return Task.CompletedTask;
            });
        }
        catch (Exception exception)
        {
            // The banner keeps what it showed; the next settings change tries again.
            _logger.LogError(exception, "Couldn't check the required settings");
        }
    }

    private void Show(IReadOnlyList<SettingValidationResult> invalid)
    {
        _banner.Update([.. invalid.Select(result => _validation.GetDisplayName(result.Key))]);

        foreach (var marker in _markers.All)
        {
            var needed = _catalogue.Get(marker.Operation).Settings;
            marker.Update([.. invalid
                .Where(result => needed.Contains(result.Key))
                .Select(result => result.Reason ?? _validation.GetDisplayName(result.Key))]);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _disposed = true;
        _subscription?.Dispose();
        if (_watchesSettingsWindow)
        {
            _settingsWindow.Closed -= OnSettingsWindowClosed;
            _watchesSettingsWindow = false;
        }
    }

    private void OnSettingsWindowClosed(object? sender, EventArgs e) => _dispatcher.Post(Refresh);
}