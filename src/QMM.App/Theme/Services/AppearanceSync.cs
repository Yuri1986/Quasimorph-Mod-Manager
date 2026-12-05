using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.App.Theme.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Theme.Services;

/// <summary>
/// <see cref="IAppearanceSync" /> that listens to the settings. Register it as a singleton: it holds the change
/// subscription, which <see cref="Dispose" /> ends.
/// </summary>
public sealed class AppearanceSync(
    IOptionsMonitor<QmmSettings> settings,
    IAccentPalette palette,
    IAppearance appearance,
    IUiDispatcher dispatcher,
    ILogger<AppearanceSync> logger) : IAppearanceSync, IDisposable
{
    private IDisposable? _subscription;
    private (ThemeSetting Theme, AccentSetting Accent)? _applied;

    /// <inheritdoc />
    public void Start()
    {
        Apply(settings.CurrentValue);
        _subscription ??= settings.OnChange(changed => dispatcher.Post(() => Apply(changed)));
    }

    /// <inheritdoc />
    public void Preview(ThemeSetting theme, AccentSetting accent)
    {
        if (_applied == (theme, accent))
        {
            return;
        }

        appearance.Apply(theme, palette.Get(accent));
        _applied = (theme, accent);
    }

    /// <inheritdoc />
    public void EndPreview() => Apply(settings.CurrentValue);

    /// <summary>
    /// Stops listening to the settings.
    /// </summary>
    public void Dispose()
    {
        _subscription?.Dispose();
        _subscription = null;
    }

    private void Apply(QmmSettings current)
    {
        var wanted = (current.Theme, current.Accent);
        if (_applied == wanted)
        {
            return;
        }

        appearance.Apply(current.Theme, palette.Get(current.Accent));
        if (_applied is not null && logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Appearance changed: theme {Theme}, accent {Accent}", current.Theme, current.Accent);
        }

        _applied = wanted;
    }
}