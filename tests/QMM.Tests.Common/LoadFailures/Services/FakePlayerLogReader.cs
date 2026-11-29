using QMM.Core.LoadFailures.Abstractions;
using QMM.Core.LoadFailures.Models;

namespace QMM.Tests.Common.LoadFailures.Services;

/// <summary>
/// An <see cref="IPlayerLogReader" /> that returns <see cref="Report" /> (or throws <see cref="Failure" />) and counts
/// the reads.
/// </summary>
public sealed class FakePlayerLogReader : IPlayerLogReader
{
    /// <summary>
    /// What the next read returns; <see langword="null" /> means there is no <c>Player.log</c>.
    /// </summary>
    public PlayerLogReport? Report { get; set; }

    /// <summary>
    /// When set, reads throw it.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <summary>
    /// How many reads ran.
    /// </summary>
    public int ReadCount { get; private set; }

    /// <inheritdoc />
    public Task<PlayerLogReport?> ReadAsync(CancellationToken cancellationToken = default)
    {
        ReadCount++;
        return Failure is null ? Task.FromResult(Report) : Task.FromException<PlayerLogReport?>(Failure);
    }
}