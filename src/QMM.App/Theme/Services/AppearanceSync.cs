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
public sealed class AppearanceSync : IAppearanceSync, IDisposable
{
    private IDisposable? _subscription;
    private (ThemeSetting Theme, AccentSetting Accent)? _applied;

    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IAccentPalette _palette;
    private readonly IAppearance _appearance;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<AppearanceSync> _logger;

    public AppearanceSync(
        IOptionsMonitor<QmmSettings> settings,
        IAccentPalette palette,
        IAppearance appearance,
        IUiDispatcher dispatcher,
        ILogger<AppearanceSync> logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(appearance);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _palette = palette;
        _appearance = appearance;
        _dispatcher = dispatcher;
        _logger = logger;
    }

    /// <inheritdoc />
    public void Start()
    {
        Apply(_settings.CurrentValue);
        _subscription ??= _settings.OnChange(changed => _dispatcher.Post(() => Apply(changed)));
    }

    /// <inheritdoc />
    public void Preview(ThemeSetting theme, AccentSetting accent)
    {
        if (_applied == (theme, accent))
        {
            return;
        }

        _appearance.Apply(theme, _palette.Get(accent));
        _applied = (theme, accent);
    }

    /// <inheritdoc />
    public void EndPreview() => Apply(_settings.CurrentValue);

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

        _appearance.Apply(current.Theme, _palette.Get(current.Accent));
        if (_applied is not null && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Appearance changed: theme {Theme}, accent {Accent}", current.Theme, current.Accent);
        }

        _applied = wanted;
    }
}