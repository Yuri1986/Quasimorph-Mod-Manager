using QMM.Core.Logging.Abstractions;

namespace QMM.Tests.Common.Logging.Services;

/// <summary>
/// <see cref="INewLogFileStarter" /> that counts its calls.
/// </summary>
public sealed class FakeNewLogFileStarter : INewLogFileStarter
{
    /// <summary>
    /// How many times a new file was started.
    /// </summary>
    public int Starts { get; private set; }

    /// <inheritdoc />
    public Task StartAsync()
    {
        Starts++;
        return Task.CompletedTask;
    }
}