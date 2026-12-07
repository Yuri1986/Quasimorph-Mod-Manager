using Microsoft.Extensions.DependencyInjection;

using QMM.Core.SelfRemoval.Abstractions;
using QMM.Platform.Linux.SelfRemoval.Services;
using QMM.Platform.Windows.SelfRemoval.Services;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers "Remove QMM from this computer" for the running OS (ADR 0014). Needs the installer and desktop
/// integration registrations.
/// </summary>
public static class SelfRemovalServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IQmmRemoval" />. Transient: it holds no state and nothing to dispose.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddQmmPlatformSelfRemoval(this IServiceCollection services)
    {
        return services.AddPerOs<IQmmRemoval>(typeof(WindowsQmmRemoval), typeof(LinuxQmmRemoval), ServiceLifetime.Transient);
    }
}