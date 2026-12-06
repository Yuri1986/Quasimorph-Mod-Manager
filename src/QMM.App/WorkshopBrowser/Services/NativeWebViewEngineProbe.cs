using Avalonia.Platform;

using Microsoft.Extensions.Logging;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWebViewEngineProbe" /> over <see cref="WebViewAdapterInfo.GetAdapterInfo" />, in the order Avalonia
/// tries the engines. Engines of another OS report themselves as unsupported, so no OS check is needed here.
/// </summary>
public sealed class NativeWebViewEngineProbe : IWebViewEngineProbe
{
    private static readonly WebViewAdapterType[] Engines =
    [
        WebViewAdapterType.WebView2,
        WebViewAdapterType.WebView1,
        WebViewAdapterType.WpeWebKit,
        WebViewAdapterType.WebKitGtk,
    ];

    private readonly ILogger<NativeWebViewEngineProbe> _logger;

    public NativeWebViewEngineProbe(ILogger<NativeWebViewEngineProbe> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc />
    public WebViewEngineStatus Probe()
    {
        string? reason = null;
        foreach (var engine in Engines)
        {
            DetailedWebViewAdapterInfo info;
            try
            {
                info = WebViewAdapterInfo.GetAdapterInfo(engine);
            }
            catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException or TypeInitializationException or InvalidOperationException)
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug(exception, "Checking the {Engine} web view engine failed", engine);
                }

                continue;
            }

            if (info.IsSupported && info.IsInstalled)
            {
                return new WebViewEngineStatus(true, $"{info.Type} {info.Version}".TrimEnd(), null);
            }

            if (info.IsSupported)
            {
                reason ??= info.UnavailableReason;
            }
        }

        return new WebViewEngineStatus(false, null, reason ?? "No web view engine was found.");
    }
}