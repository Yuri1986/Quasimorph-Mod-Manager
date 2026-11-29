using QMM.App.WorkshopBrowser.Abstractions;

namespace QMM.Tests.Common.WorkshopBrowser.Services;

/// <summary>
/// An <see cref="IWorkshopWebViewFactory" /> that creates <see cref="FakeWorkshopWebView" />s and remembers them.
/// </summary>
public sealed class FakeWorkshopWebViewFactory : IWorkshopWebViewFactory
{
    private readonly List<FakeWorkshopWebView> _created = [];

    /// <summary>
    /// Every web view created, in order.
    /// </summary>
    public IReadOnlyList<FakeWorkshopWebView> Created => _created;

    /// <summary>
    /// The last web view created.
    /// </summary>
    public FakeWorkshopWebView Last => _created[^1];

    /// <inheritdoc />
    public IWorkshopWebView Create()
    {
        var webView = new FakeWorkshopWebView();
        _created.Add(webView);
        return webView;
    }
}