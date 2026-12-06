using Microsoft.Extensions.DependencyInjection;

using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers the OS's Workshop browser details (F19).
/// </summary>
public static class PlatformWorkshopBrowserServiceCollectionExtensions
{
    /// <summary>
    /// Adds the <see cref="WebViewEnginePlatform" /> of the running OS: the Microsoft Edge WebView2 Runtime on Windows,
    /// WPE WebKit or WebKitGTK on Linux. A singleton instance: constant text.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddQmmPlatformWorkshopBrowser(this IServiceCollection services)
    {
        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton(new WebViewEnginePlatform(
                "Install the Microsoft Edge WebView2 Runtime (https://developer.microsoft.com/microsoft-edge/webview2/), then open the Workshop browser again."));
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddSingleton(new WebViewEnginePlatform(
                "Install WebKitGTK: libwebkit2gtk-4.1-0 on Debian or Ubuntu, webkit2gtk4.1 on Fedora, or webkit2gtk-4.1 on Arch. "
                + "WPE WebKit (libWPEWebKit-2.0) works too. Then open the Workshop browser again."));
        }
        else
        {
            throw new PlatformNotSupportedException("QMM runs on Windows and Linux.");
        }

        return services;
    }
}