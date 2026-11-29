using QMM.Core.WorkshopBrowser.Abstractions;

namespace QMM.Platform.Linux.WorkshopBrowser.Services;

/// <summary>
/// The Workshop browser's engine on Linux: WPE WebKit or WebKitGTK.
/// </summary>
public sealed class LinuxWebViewEnginePlatform : IWebViewEnginePlatform
{
    /// <inheritdoc />
    public string MissingEngineHint =>
        "Install WebKitGTK: libwebkit2gtk-4.1-0 on Debian or Ubuntu, webkit2gtk4.1 on Fedora, or webkit2gtk-4.1 on Arch. "
        + "WPE WebKit (libWPEWebKit-2.0) works too. Then open the Workshop browser again.";
}