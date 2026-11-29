using QMM.App.Game.Abstractions;

namespace QMM.Tests.Common.Game.Services;

/// <summary>
/// <see cref="IGameActions" /> that records which actions ran.
/// </summary>
public sealed class RecordingGameActions : IGameActions
{
    private readonly List<string> _calls = [];

    /// <summary>
    /// The actions called, by method name, in order.
    /// </summary>
    public IReadOnlyList<string> Calls => _calls;

    /// <inheritdoc />
    public Task LaunchGameAsync() => Record(nameof(LaunchGameAsync));

    /// <inheritdoc />
    public Task OpenModsFolderAsync() => Record(nameof(OpenModsFolderAsync));

    /// <inheritdoc />
    public Task OpenGameDataFolderAsync() => Record(nameof(OpenGameDataFolderAsync));

    private Task Record(string call)
    {
        _calls.Add(call);
        return Task.CompletedTask;
    }
}