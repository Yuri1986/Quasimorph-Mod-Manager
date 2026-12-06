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
public sealed class NativeWorkshopWebViewFactory : IWorkshopWebViewFactory
{
    private readonly IAppDataPaths _paths;
    private readonly IFileSystem _fileSystem;
    private readonly StartupOptions _options;
    private readonly ILogger<NativeWorkshopWebViewFactory> _logger;

    public NativeWorkshopWebViewFactory(
        IAppDataPaths paths,
        IFileSystem fileSystem,
        StartupOptions options,
        ILogger<NativeWorkshopWebViewFactory> logger)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _paths = paths;
        _fileSystem = fileSystem;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public IWorkshopWebView Create()
    {
        _fileSystem.Directory.CreateDirectory(_paths.WebViewFolder);
        return new NativeWorkshopWebView(_paths.WebViewFolder, DebugArguments());
    }

    private string? DebugArguments()
    {
        if (_options.WebViewDebugPort is not { } port)
        {
            return null;
        }

        _logger.LogWarning("The Workshop browser serves the DevTools Protocol on port {Port} (--webview-debug-port)", port);
        return string.Create(CultureInfo.InvariantCulture, $"--remote-debugging-port={port}");
    }
}