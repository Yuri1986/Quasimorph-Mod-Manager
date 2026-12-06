using Microsoft.Extensions.DependencyInjection;

using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Platform.Linux.WorkshopBrowser.Services;
using QMM.Platform.Windows.WorkshopBrowser.Services;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers the OS's Workshop browser details (F19).
/// </summary>
public static class PlatformWorkshopBrowserServiceCollectionExtensions
{
    /// <summary>
    /// Adds the <see cref="IWebViewEnginePlatform" /> of the running OS.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddQmmPlatformWorkshopBrowser(this IServiceCollection services)
    {
        // Transient: constant text, no state.
        if (OperatingSystem.IsWindows())
        {
            services.AddTransient<IWebViewEnginePlatform, WindowsWebViewEnginePlatform>();
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddTransient<IWebViewEnginePlatform, LinuxWebViewEnginePlatform>();
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows and Linux.");
        }

        return services;
    }
}