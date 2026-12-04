using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.Tests.Common.ModLists.Services;

/// <summary>
/// <see cref="IModListStore" /> in memory, or throwing <see cref="Failure" /> on save.
/// </summary>
public sealed class FakeModListStore : IModListStore
{
    /// <summary>
    /// What the file holds.
    /// </summary>
    public ModListsDocument Document { get; set; } = ModListsDocument.Empty;

    /// <summary>
    /// How many saves happened.
    /// </summary>
    public int SaveCount { get; private set; }

    /// <summary>
    /// The exception every save throws, or <see langword="null" /> to succeed.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <inheritdoc />
    public Task<ModListsDocument> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Document);

    /// <inheritdoc />
    public Task SaveAsync(ModListsDocument document, CancellationToken cancellationToken = default)
    {
        if (Failure is not null)
        {
            return Task.FromException(Failure);
        }

        Document = document;
        SaveCount++;
        return Task.CompletedTask;
    }
}