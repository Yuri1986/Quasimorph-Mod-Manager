using Microsoft.Extensions.DependencyInjection;

using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.DesktopIntegration.Services;
using QMM.Platform.Linux.DesktopIntegration.Services;
using QMM.Platform.Windows.DesktopIntegration.Services;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers QMM's own application-menu entry and desktop shortcut (ADR 0014), choosing the implementation for the
/// running OS. On Linux it needs an <c>IApplicationIcon</c> and an <c>ApplicationExecutable</c> from QMM.App.
/// </summary>
public static class DesktopIntegrationServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IDesktopIntegration" />. All are transient: they hold no state and nothing to dispose.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddQmmPlatformDesktopIntegration(this IServiceCollection services)
    {
        services.AddPerOs<IDesktopIntegration>(
            typeof(WindowsDesktopIntegration),
            typeof(LinuxDesktopIntegration),
            ServiceLifetime.Transient);

        if (OperatingSystem.IsLinux())
        {
            services.AddTransient<IDesktopEntryFormatter, DesktopEntryFormatter>();
        }

        return services;
    }
}