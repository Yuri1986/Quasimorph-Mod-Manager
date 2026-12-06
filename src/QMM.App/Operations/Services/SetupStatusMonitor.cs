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
/// every marker from that result. Register it as a singleton (it holds a change subscription).
/// </summary>
public sealed class SetupStatusMonitor : ISetupStatusMonitor, IDisposable
{
    private IDisposable? _subscription;
    private bool _watchesSettingsWindow;

    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IOperationPreflight _preflight;
    private readonly IOperationRequirementsCatalogue _catalogue;
    private readonly ISettingsValidationService _validation;
    private readonly SetupBannerViewModel _banner;
    private readonly OperationMarkersViewModel _markers;
    private readonly ISettingsWindowOpener _settingsWindow;
    private readonly IUiDispatcher _dispatcher;

    public SetupStatusMonitor(
        IOptionsMonitor<QmmSettings> settings,
        IOperationPreflight preflight,
        IOperationRequirementsCatalogue catalogue,
        ISettingsValidationService validation,
        SetupBannerViewModel banner,
        OperationMarkersViewModel markers,
        ISettingsWindowOpener settingsWindow,
        IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(preflight);
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(validation);
        ArgumentNullException.ThrowIfNull(banner);
        ArgumentNullException.ThrowIfNull(markers);
        ArgumentNullException.ThrowIfNull(settingsWindow);
        ArgumentNullException.ThrowIfNull(dispatcher);
        _settings = settings;
        _preflight = preflight;
        _catalogue = catalogue;
        _validation = validation;
        _banner = banner;
        _markers = markers;
        _settingsWindow = settingsWindow;
        _dispatcher = dispatcher;
    }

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

    // Computes the banner and markers now, on the UI thread.
    private void Refresh()
    {
        var invalid = _preflight.CheckRequiredSettings();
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
        _subscription?.Dispose();
        if (_watchesSettingsWindow)
        {
            _settingsWindow.Closed -= OnSettingsWindowClosed;
            _watchesSettingsWindow = false;
        }
    }

    private void OnSettingsWindowClosed(object? sender, EventArgs e) => _dispatcher.Post(Refresh);
}