using QMM.App.Shell.Abstractions;

namespace QMM.Tests.Common.Shell.Services;

/// <summary>
/// <see cref="IFolderOpener" /> that records the folders it was asked to open.
/// </summary>
public sealed class RecordingFolderOpener : IFolderOpener
{
    private readonly List<string> _opened = [];

    /// <summary>
    /// The folders opened, in order.
    /// </summary>
    public IReadOnlyList<string> Opened => _opened;

    /// <inheritdoc />
    public Task OpenAsync(string folder, string description)
    {
        _opened.Add(folder);
        return Task.CompletedTask;
    }
}