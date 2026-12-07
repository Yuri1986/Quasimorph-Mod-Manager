using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Secrets.Abstractions;
using QMM.Platform.Linux.Secrets.Services;
using QMM.Platform.Windows.Secrets.Services;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers the running OS's protected secret storage (F17). Needs <c>AddQmmPlatform()</c> and
/// <c>AddQmmAppData()</c>.
/// </summary>
public static class PlatformSecretsServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="ISecretStore" />: DPAPI on Windows, <c>0600</c> files on Linux.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddQmmPlatformSecrets(this IServiceCollection services)
    {
        return services.AddPerOs<ISecretStore>(typeof(WindowsSecretStore), typeof(LinuxSecretStore), ServiceLifetime.Transient);
    }
}