namespace QMM.Tests.Unit.Queue.WhenStoringQueue;

/// <summary>
/// A save of <c>queue.json</c> that fails becomes the queue's problem until a later save works.
/// </summary>
public class ForFailedSave : QueueTestBase
{
    [Test]
    public async Task AFailedSave_IsTheProblem_UntilASaveWorks()
    {
        using var queue = CreateQueue();
        FileSystem.MoveFault = (_, destination) =>
            destination == QueueFile ? new IOException("The disk is full.") : null;

        await queue.AddAsync([Entry(1)]);

        await Assert.That(queue.Entries).IsEquivalentTo([Entry(1)]);
        await Assert.That(queue.Problem).IsEqualTo("The download queue couldn't be saved: The disk is full.");

        FileSystem.MoveFault = null;
        await queue.AddAsync([Entry(2)]);

        await Assert.That(queue.Problem).IsNull();
    }
}