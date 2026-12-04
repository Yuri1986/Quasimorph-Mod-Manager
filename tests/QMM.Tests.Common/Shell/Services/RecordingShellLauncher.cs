using QMM.Core.Shell.Abstractions;

namespace QMM.Tests.Common.Shell.Services;

/// <summary>
/// <see cref="IShellLauncher" /> that records what it was asked to open, or throws <see cref="Failure" />.
/// </summary>
public sealed class RecordingShellLauncher : IShellLauncher
{
    private readonly List<string> _opened = [];

    /// <summary>
    /// The folders, URLs and log files opened, in order.
    /// </summary>
    public IReadOnlyList<string> Opened => _opened;

    /// <summary>
    /// The exception every call throws, or <see langword="null" /> to succeed.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <inheritdoc />
    public Task OpenFolderAsync(string path, CancellationToken cancellationToken) => Record(path);

    /// <inheritdoc />
    public Task OpenUrlAsync(Uri url, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(url);
        return Record(url.AbsoluteUri);
    }

    /// <inheritdoc />
    public Task OpenLogFileAsync(string path, CancellationToken cancellationToken) => Record(path);

    private Task Record(string target)
    {
        if (Failure is not null)
        {
            return Task.FromException(Failure);
        }

        _opened.Add(target);
        return Task.CompletedTask;
    }
}