using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Models;

namespace QMM.Tests.Common.WorkshopBrowser.Services;

/// <summary>
/// An <see cref="IWebViewEngineProbe" /> that answers <see cref="Status" />: an installed engine unless a test says
/// otherwise.
/// </summary>
public sealed class FixedWebViewEngineProbe : IWebViewEngineProbe
{
    /// <summary>
    /// The answer.
    /// </summary>
    public WebViewEngineStatus Status { get; set; } = new(true, "Fake 1.0", null);

    /// <inheritdoc />
    public WebViewEngineStatus Probe() => Status;
}