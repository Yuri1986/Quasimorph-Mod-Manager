using Microsoft.Extensions.DependencyInjection;

using QMM.App.Theme.Abstractions;
using QMM.App.Theme.Services;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the Theme and Accent settings' effect on the app.
/// </summary>
public static class AppThemeServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IAppearanceSync" /> and what it uses.
    /// </summary>
    public static IServiceCollection AddQmmAppTheme(this IServiceCollection services)
    {
        services.AddTransient<IAccentPalette, AccentPalette>();
        services.AddTransient<IAppearance, AvaloniaAppearance>();
        services.AddSingleton<IAppearanceSync, AppearanceSync>();
        return services;
    }
}