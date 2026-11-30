using QMM.Core.WorkshopBrowser.Abstractions;

namespace QMM.Tests.Common.WorkshopBrowser.Services;

/// <summary>
/// An <see cref="IWorkshopScriptSource" /> that answers <see cref="Script" />; missing (<see langword="null" />) unless
/// a test sets it.
/// </summary>
public sealed class FakeWorkshopScriptSource : IWorkshopScriptSource
{
    /// <summary>
    /// The script to answer, or <see langword="null" /> for a missing file.
    /// </summary>
    public string? Script { get; set; }

    /// <summary>
    /// How many times the script was read.
    /// </summary>
    public int Reads { get; private set; }

    /// <inheritdoc />
    public Task<string?> ReadAsync(CancellationToken cancellationToken = default)
    {
        Reads++;
        return Task.FromResult(Script);
    }
}