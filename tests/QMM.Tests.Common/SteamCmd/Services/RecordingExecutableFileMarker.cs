using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Tests.Common.SteamCmd.Services;

/// <summary>
/// <see cref="IExecutableFileMarker" /> that only records the files it was asked to mark.
/// </summary>
public sealed class RecordingExecutableFileMarker : IExecutableFileMarker
{
    private readonly List<string> _marked = [];

    /// <summary>
    /// The files marked, in order.
    /// </summary>
    public IReadOnlyList<string> Marked => _marked;

    /// <inheritdoc />
    public void MarkExecutable(string path) => _marked.Add(path);
}