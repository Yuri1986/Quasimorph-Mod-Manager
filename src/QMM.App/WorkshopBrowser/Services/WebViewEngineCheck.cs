using Microsoft.Extensions.Logging;

using QMM.App.Queue.Models;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWebViewEngineCheck" /> over <see cref="IWebViewEngineProbe" /> and the running OS's
/// <see cref="WebViewEnginePlatform" />: it turns a missing engine into the window's explanation. Holds no state, so
/// it is transient.
/// </summary>
public sealed class WebViewEngineCheck : IWebViewEngineCheck
{
    private readonly IWebViewEngineProbe _probe;
    private readonly WebViewEnginePlatform _platform;
    private readonly ILogger<WebViewEngineCheck> _logger;

    public WebViewEngineCheck(IWebViewEngineProbe probe, WebViewEnginePlatform platform, ILogger<WebViewEngineCheck> logger)
    {
        ArgumentNullException.ThrowIfNull(probe);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(logger);
        _probe = probe;
        _platform = platform;
        _logger = logger;
    }

    /// <inheritdoc />
    public WebViewEngineStatus Check() =>
        _probe.Probe() switch
        {
            WebViewEngineUnavailable unavailable => Missing(unavailable.Reason),
            var status => status,
        };

    private WebViewEngineMissing Missing(string reason)
    {
        _logger.LogWarning("The Workshop browser can't open: {Reason}", reason);
        return new WebViewEngineMissing(
            $"The Workshop browser needs a web view engine, and none is installed ({reason}). "
            + $"{_platform.MissingEngineHint}{Environment.NewLine}{Environment.NewLine}"
            + $"Adding mods by link or ID keeps working ({AddByLinkMenuText.Path}).");
    }
}