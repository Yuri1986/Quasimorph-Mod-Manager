using Microsoft.Extensions.DependencyInjection;

using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Core.DependencyInjection;

/// <summary>
/// Registers the Workshop browser's URL rules (F19): page classification, the navigation restriction and the page
/// message parser; and the page script's file and state script (F20).
/// </summary>
public static class WorkshopBrowserServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IWorkshopPageClassifier" />, <see cref="IWorkshopNavigationPolicy" /> and
    /// <see cref="IWorkshopPageMessageParser" />, <see cref="IWorkshopPageStateScript" />,
    /// <see cref="IWorkshopScriptVersionReader" /> and <see cref="IWorkshopScriptSource" />. The script source needs a
    /// <c>WorkshopScriptLocation</c>, which the app registers, and <c>AddQmmAppData</c>.
    /// </summary>
    public static IServiceCollection AddQmmWorkshopBrowser(this IServiceCollection services)
    {
        // Transient: no state.
        services.AddTransient<IWorkshopPageClassifier, WorkshopPageClassifier>();
        services.AddTransient<IWorkshopNavigationPolicy, WorkshopNavigationPolicy>();
        services.AddTransient<IWorkshopPageMessageParser, WorkshopPageMessageParser>();
        services.AddTransient<IWorkshopPageStateScript, WorkshopPageStateScript>();
        services.AddTransient<IWorkshopScriptVersionReader, WorkshopScriptVersionReader>();
        // Singleton: it remembers which script it last logged. It still reads the files on each call, so an edited
        // script is used without a restart.
        services.AddSingleton<IWorkshopScriptSource, FileWorkshopScriptSource>();
        return services;
    }
}