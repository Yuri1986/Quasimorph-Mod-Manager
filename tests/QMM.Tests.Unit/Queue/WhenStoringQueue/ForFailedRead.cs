using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.Queue.Models;
using QMM.Core.Storage.Abstractions;

namespace QMM.Tests.Unit.Queue.WhenStoringQueue;

/// <summary>
/// A read of <c>queue.json</c> that didn't end never leads to the file being overwritten.
/// </summary>
public class ForFailedRead : QueueTestBase
{
    private readonly IJsonFileStore<QueueDocument> _store = Substitute.For<IJsonFileStore<QueueDocument>>();

    [Test]
    public async Task ACancelledRead_IsRepeatedByTheNextChange_SoTheFileKeepsItsEntries()
    {
        _store.LoadAsync(QueueFile, Arg.Any<CancellationToken>())
            .Returns(
                _ => throw new OperationCanceledException(),
                _ => Task.FromResult<QueueDocument?>(new QueueDocument([Entry(1)])));
        using var queue = CreateQueue(_store);
        await Assert.That(() => queue.LoadAsync()).Throws<OperationCanceledException>();

        await queue.AddAsync([Entry(2)]);

        await Assert.That(queue.Entries).IsEquivalentTo([Entry(1), Entry(2)]);
        await _store.Received(1).SaveAsync(
            QueueFile,
            Arg.Is<QueueDocument>(document => document.Entries.Count == 2),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AFileThatCantBeRead_IsNeverOverwritten()
    {
        _store.LoadAsync(QueueFile, Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("The file is locked."));
        using var queue = CreateQueue(_store);

        await queue.LoadAsync();
        await queue.AddAsync([Entry(2)]);

        await Assert.That(queue.Entries).IsEquivalentTo([Entry(2)]);
        await Assert.That(queue.Problem).Contains("The file is locked.");
        await Assert.That(queue.Problem).Contains("isn't saved");
        await _store.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!, default);
    }
}