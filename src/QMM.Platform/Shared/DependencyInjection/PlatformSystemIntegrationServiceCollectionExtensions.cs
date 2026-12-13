using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GameProcess.Abstractions;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Shell.Models;
using QMM.Core.Trash.Abstractions;
using QMM.Platform.Linux.GameProcess.Services;
using QMM.Platform.Linux.Trash.Services;
using QMM.Platform.Shared.Processes.Services;
using QMM.Platform.Windows.GameProcess.Services;
using QMM.Platform.Windows.Trash.Services;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers the per-OS half of the trash, game-process detection and shell open (F05). The OS-independent half comes
/// from QMM.Core's <c>AddQmmSystemIntegration()</c>.
/// </summary>
public static class PlatformSystemIntegrationServiceCollectionExtensions
{
    /// <summary>
    /// Adds the running OS's system trashes (in the order they are tried), game-process detector and
    /// <see cref="ShellOpener" />: <c>explorer</c> on Windows, which returns exit code 1 even after opening a window (so
    /// its exit code is ignored), and <c>xdg-open</c> on Linux; and <see cref="UrlOpener" />: <c>rundll32
    /// url.dll,FileProtocolHandler</c> on Windows (explorer can't open an address with <c>=</c> in it) and <c>xdg-open</c>
    /// on Linux. The openers are singleton instances (constant values); the rest is transient.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddQmmPlatformSystemIntegration(this IServiceCollection services)
    {
        services.AddTransient<IRunningProcessList, SystemRunningProcessList>();
        services.AddPerOs<IGameProcessDetector>(
            typeof(WindowsGameProcessDetector),
            typeof(LinuxGameProcessDetector),
            ServiceLifetime.Transient);

        services.AddPerOs<ISystemTrash>(
            [typeof(WindowsRecycleBin)],
            [typeof(GioTrash), typeof(FreedesktopHomeTrash)],
            ServiceLifetime.Transient);
        services.AddPerOs(
            windows: new UrlOpener("rundll32", "url.dll,FileProtocolHandler", ExitCodeIsReliable: false),
            linux: new UrlOpener("xdg-open", LeadingArgument: null, ExitCodeIsReliable: true));
        return services.AddPerOs(
            windows: new ShellOpener("explorer", ExitCodeIsReliable: false),
            linux: new ShellOpener("xdg-open", ExitCodeIsReliable: true));
    }
}