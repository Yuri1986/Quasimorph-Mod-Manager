using QMM.App.Shell.Abstractions;

namespace QMM.Tests.Common.Shell.Services;

/// <summary>
/// <see cref="IPageOpener" /> that records the pages it was asked to open.
/// </summary>
public sealed class RecordingPageOpener : IPageOpener
{
    private readonly List<Uri> _opened = [];

    /// <summary>
    /// The pages opened, in order.
    /// </summary>
    public IReadOnlyList<Uri> Opened => _opened;

    /// <inheritdoc />
    public Task OpenAsync(Uri page, string description)
    {
        _opened.Add(page);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<string?> TryOpenAsync(Uri page)
    {
        _opened.Add(page);
        return Task.FromResult<string?>(null);
    }
}