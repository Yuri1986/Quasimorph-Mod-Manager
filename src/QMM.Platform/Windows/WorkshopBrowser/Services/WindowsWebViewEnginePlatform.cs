using QMM.Core.WorkshopBrowser.Abstractions;

namespace QMM.Platform.Windows.WorkshopBrowser.Services;

/// <summary>
/// The Workshop browser's engine on Windows: the Microsoft Edge WebView2 Runtime.
/// </summary>
public sealed class WindowsWebViewEnginePlatform : IWebViewEnginePlatform
{
    /// <inheritdoc />
    public string MissingEngineHint =>
        "Install the Microsoft Edge WebView2 Runtime (https://developer.microsoft.com/microsoft-edge/webview2/), then open the Workshop browser again.";
}