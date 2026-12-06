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
public sealed class SetupStatusMonitor(
    IOptionsMonitor<QmmSettings> settings,
    IOperationPreflight preflight,
    IOperationRequirementsCatalogue catalogue,
    ISettingsValidationService validation,
    SetupBannerViewModel banner,
    OperationMarkersViewModel markers,
    ISettingsWindowOpener settingsWindow,
    IUiDispatcher dispatcher) : ISetupStatusMonitor, IDisposable
{
    private IDisposable? _subscription;
    private bool _watchesSettingsWindow;

    /// <inheritdoc />
    public void Start()
    {
        Refresh();
        _subscription ??= settings.OnChange((_, _) => dispatcher.Post(Refresh));
        if (!_watchesSettingsWindow)
        {
            settingsWindow.Closed += OnSettingsWindowClosed;
            _watchesSettingsWindow = true;
        }
    }

    // Computes the banner and markers now, on the UI thread.
    private void Refresh()
    {
        var invalid = preflight.CheckRequiredSettings();
        banner.Update([.. invalid.Select(result => validation.GetDisplayName(result.Key))]);

        foreach (var marker in markers.All)
        {
            var needed = catalogue.Get(marker.Operation).Settings;
            marker.Update([.. invalid
                .Where(result => needed.Contains(result.Key))
                .Select(result => result.Reason ?? validation.GetDisplayName(result.Key))]);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _subscription?.Dispose();
        if (_watchesSettingsWindow)
        {
            settingsWindow.Closed -= OnSettingsWindowClosed;
            _watchesSettingsWindow = false;
        }
    }

    private void OnSettingsWindowClosed(object? sender, EventArgs e) => dispatcher.Post(Refresh);
}