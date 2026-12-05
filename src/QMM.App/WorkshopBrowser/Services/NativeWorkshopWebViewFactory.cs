using System.Globalization;
using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.App.Startup.Models;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.AppData.Abstractions;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopWebViewFactory" /> that creates <see cref="NativeWorkshopWebView" />s on the profile in
/// <see cref="IAppDataPaths.WebViewFolder" />, creating the folder first. With the test-only
/// <see cref="StartupOptions.WebViewDebugPort" /> it opens WebView2's DevTools port.
/// </summary>
public sealed class NativeWorkshopWebViewFactory(
    IAppDataPaths paths,
    IFileSystem fileSystem,
    StartupOptions options,
    ILogger<NativeWorkshopWebViewFactory> logger) : IWorkshopWebViewFactory
{
    /// <inheritdoc />
    public IWorkshopWebView Create()
    {
        fileSystem.Directory.CreateDirectory(paths.WebViewFolder);
        return new NativeWorkshopWebView(paths.WebViewFolder, DebugArguments());
    }

    private string? DebugArguments()
    {
        if (options.WebViewDebugPort is not { } port)
        {
            return null;
        }

        logger.LogWarning("The Workshop browser serves the DevTools Protocol on port {Port} (--webview-debug-port)", port);
        return string.Create(CultureInfo.InvariantCulture, $"--remote-debugging-port={port}");
    }
}