using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Queue.Services;
using QMM.App.Queue.ViewModels;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Services;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Operations.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue;

/// <summary>
/// The real Add by ID/URL workflow with a scripted guard, recorded dialogs, a fake queue and substituted Steam
/// lookups. By default no ID is a collection, every item resolves to "Mod &lt;id&gt;" and nothing is installed.
/// </summary>
public abstract class AddToQueueWorkflowTestBase
{
    protected AddToQueueWorkflowTestBase()
    {
        Workflow = new AddToQueueWorkflow(
            Guard,
            Dialogs,
            new ModInputClassifier(new WorkshopUrls(new QueryStringReader()), new GitHubUrls()),
            Expander,
            Resolver,
            GitHubResolver,
            Queue,
            Library,
            new OperationTracker(),
            NullLogger<AddToQueueWorkflow>.Instance);
        Expander.ExpandAsync(Arg.Any<IReadOnlyList<ulong>>(), Arg.Any<CancellationToken>()).Returns(call =>
            new WorkshopCollectionExpansion([.. call.Arg<IReadOnlyList<ulong>>().Distinct()], [], null));
        Resolver.ResolveAsync(Arg.Any<IReadOnlyList<ulong>>(), Arg.Any<CancellationToken>()).Returns(call =>
            new WorkshopQueueCandidates([.. call.Arg<IReadOnlyList<ulong>>().Distinct().Select(id => Entry(id, $"Mod {id}"))], [], null));
        Library.LoadAsync(Arg.Any<CancellationToken>()).Returns(LibrarySnapshot.Empty);
    }

    protected ScriptedOperationGuard Guard { get; } = new();

    protected RecordingDialogService Dialogs { get; } = new();

    protected IWorkshopCollectionExpander Expander { get; } = Substitute.For<IWorkshopCollectionExpander>();

    protected IWorkshopQueueCandidateResolver Resolver { get; } = Substitute.For<IWorkshopQueueCandidateResolver>();

    protected IGitHubQueueCandidateResolver GitHubResolver { get; } = Substitute.For<IGitHubQueueCandidateResolver>();

    protected FakeDownloadQueue Queue { get; } = new();

    protected ILibraryLoader Library { get; } = Substitute.For<ILibraryLoader>();

    protected LibraryFixture Fixture { get; } = new();

    protected AddToQueueWorkflow Workflow { get; }

    protected static QueueEntry Entry(ulong id, string title) =>
        new(new WorkshopModSource(id), title, null, FakeClock.DefaultStart);

    protected static ClassifiedInput Input(ulong id) =>
        new(id.ToString(System.Globalization.CultureInfo.InvariantCulture), ModInputKind.Workshop, WorkshopId: id);

    /// <summary>
    /// The next Add by ID/URL dialog gets <paramref name="text" /> and is closed with "Add".
    /// </summary>
    protected void Type(string text) => Dialogs.AnswerDialog<AddByIdViewModel>(dialog =>
    {
        dialog.Text = text;
        dialog.AddCommand.Execute(null);
        return dialog.Result;
    });

    /// <summary>
    /// The next Add by link or ID dialog gets <paramref name="text" /> and is closed with "Add and download all".
    /// </summary>
    protected void TypeAndDownload(string text) => Dialogs.AnswerDialog<AddByIdViewModel>(dialog =>
    {
        dialog.Text = text;
        dialog.AddAndDownloadCommand.Execute(null);
        return dialog.Result;
    });

    /// <summary>
    /// Makes the expander report <paramref name="collections" /> as collections; every other ID stays an item.
    /// </summary>
    protected void WithCollections(params WorkshopCollection[] collections) =>
        Expander.ExpandAsync(Arg.Any<IReadOnlyList<ulong>>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var ids = call.Arg<IReadOnlyList<ulong>>().Distinct().ToList();
            return new WorkshopCollectionExpansion(
                [.. ids.Where(id => collections.All(collection => collection.Id != id))],
                [.. collections.Where(collection => ids.Contains(collection.Id))],
                null);
        });

    /// <summary>
    /// Makes the mods folder hold one Workshop mod per ID.
    /// </summary>
    protected void WithInstalled(params ulong[] ids) =>
        Library.LoadAsync(Arg.Any<CancellationToken>()).Returns(LibraryFixture.Snapshot(
            [.. ids.Select(id => Fixture.Mod($"{id} Mod", $"Mod{id}", new WorkshopModSource(id)))]));

    /// <summary>
    /// The queued Workshop IDs, in order.
    /// </summary>
    protected IReadOnlyList<ulong> QueuedIds => [.. Queue.Entries.Select(entry => entry.WorkshopId!.Value)];
}