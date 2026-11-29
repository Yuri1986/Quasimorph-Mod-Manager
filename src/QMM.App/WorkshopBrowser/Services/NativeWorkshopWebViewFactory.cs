using System.IO.Abstractions;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.AppData.Abstractions;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopWebViewFactory" /> that creates <see cref="NativeWorkshopWebView" />s on the profile in
/// <see cref="IAppDataPaths.WebViewFolder" />, creating the folder first.
/// </summary>
public sealed class NativeWorkshopWebViewFactory(IAppDataPaths paths, IFileSystem fileSystem) : IWorkshopWebViewFactory
{
    /// <inheritdoc />
    public IWorkshopWebView Create()
    {
        fileSystem.Directory.CreateDirectory(paths.WebViewFolder);
        return new NativeWorkshopWebView(paths.WebViewFolder);
    }
}