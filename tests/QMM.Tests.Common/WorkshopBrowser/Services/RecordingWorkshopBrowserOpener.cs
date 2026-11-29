using QMM.App.WorkshopBrowser.Abstractions;

namespace QMM.Tests.Common.WorkshopBrowser.Services;

/// <summary>
/// An <see cref="IWorkshopBrowserOpener" /> that records its calls.
/// </summary>
public sealed class RecordingWorkshopBrowserOpener : IWorkshopBrowserOpener
{
    private readonly List<ulong> _items = [];

    /// <summary>
    /// How many times <see cref="Show" /> ran.
    /// </summary>
    public int Shows { get; private set; }

    /// <summary>
    /// The items whose pages were opened, in order.
    /// </summary>
    public IReadOnlyList<ulong> Items => _items;

    /// <inheritdoc />
    public void Show() => Shows++;

    /// <inheritdoc />
    public void ShowItem(ulong id) => _items.Add(id);
}