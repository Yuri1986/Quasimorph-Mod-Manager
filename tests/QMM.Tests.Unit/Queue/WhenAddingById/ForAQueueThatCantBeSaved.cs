using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Queue.Services;
using QMM.Core.AppData.Abstractions;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Operations.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue.WhenAddingById;

/// <summary>
/// "Errors are shown, not thrown" (review AF-A11): the expander and both resolvers report problems in their results and
/// throw only on cancellation, and the queue keeps a failed save of <c>queue.json</c> as its problem (shown by the
/// queue panel), so adding to a queue that can't be saved doesn't throw either.
/// </summary>
public class ForAQueueThatCantBeSaved : AddToQueueWorkflowTestBase
{
    [Test]
    public async Task TheItemsAreQueued_AndTheFailureIsTheQueuesProblem()
    {
        var fileSystem = new FakeFileSystem();
        var queueFile = fileSystem.Path.Combine(fileSystem.Path.GetTempPath(), "qmm-add", "queue.json");
        var paths = Substitute.For<IAppDataPaths>();
        paths.QueueFile.Returns(queueFile);
        fileSystem.MoveFault = (_, destination) => destination == queueFile ? new IOException("The disk is full.") : null;
        using var queue = new DownloadQueue(
            new JsonFileStore<QueueDocument>(fileSystem, new FakeClock(), new AtomicFileWriter(fileSystem), new FreePathFinder(fileSystem), [], NullLogger<JsonFileStore<QueueDocument>>.Instance),
            paths,
            NullLogger<DownloadQueue>.Instance);
        var workflow = new AddToQueueWorkflow(
            Guard,
            Dialogs,
            new ModInputClassifier(new WorkshopUrls(new QueryStringReader()), new GitHubUrls()),
            Expander,
            Resolver,
            GitHubResolver,
            queue,
            Library,
            new OperationTracker(),
            NullLogger<AddToQueueWorkflow>.Instance);

        var result = await workflow.AddInputsAsync([Input(3348894966)]);

        await Assert.That(result.AddedWorkshopEntries.Single().WorkshopId).IsEqualTo(3348894966UL);
        await Assert.That(queue.Problem).IsEqualTo("The download queue couldn't be saved: The disk is full.");
    }
}