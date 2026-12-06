using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Common.Settings.Services;

/// <summary>
/// An <see cref="ISettingsStore" /> that keeps the file in memory and counts the saves.
/// </summary>
public sealed class InMemorySettingsStore : ISettingsStore
{
    /// <summary>
    /// What the file holds.
    /// </summary>
    public SettingsFile Current { get; set; } = new();

    /// <summary>
    /// How many times <see cref="UpdateAsync" /> saved.
    /// </summary>
    public int SaveCount { get; private set; }

    /// <summary>
    /// Thrown by every call when set, as a file that can't be read or written would.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <inheritdoc />
    public Task<SettingsFile> LoadAsync(CancellationToken cancellationToken = default) =>
        Failure is { } failure ? Task.FromException<SettingsFile>(failure) : Task.FromResult(Current);

    /// <inheritdoc />
    public Task UpdateAsync(Func<SettingsFile, SettingsFile> change, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (Failure is { } failure)
        {
            return Task.FromException(failure);
        }

        Current = change(Current);
        SaveCount++;
        return Task.CompletedTask;
    }
}