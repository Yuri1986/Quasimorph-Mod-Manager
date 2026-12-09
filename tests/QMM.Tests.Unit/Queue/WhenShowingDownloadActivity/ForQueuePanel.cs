using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Queue.WhenShowingDownloadActivity;

/// <summary>
/// The panel's tiles show Waiting and Downloading while a download works on them, over the persisted badge.
/// </summary>
public class ForQueuePanel
{
    private readonly MainWindowViewModelBuilder _builder = new();

    private static QueueEntry Entry(ulong id, string? error = null) =>
        new(new WorkshopModSource(id), "Mod", null, FakeClock.DefaultStart, error);

    [Test]
    public async Task TheTiles_FollowTheActivity_AndGoBackWhenItIsCleared()
    {
        _builder.Queue.With(Entry(1), Entry(2, error: "Failure"), Entry(3));
        var panel = _builder.Build().Queue;
        await panel.LoadAsync();

        _builder.QueueActivity.Set([Entry(1).Key, Entry(2).Key], QueueEntryActivity.Waiting);
        _builder.QueueActivity.Set([Entry(1).Key], QueueEntryActivity.Downloading);

        await Assert.That(panel.Entries.Select(row => row.StatusText)).IsEquivalentTo(
            ["Downloading", "Waiting", "Queued"],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(panel.Entries.Select(row => row.IsDownloading)).IsEquivalentTo(
            [true, false, false],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        // A failed entry being downloaded again doesn't show its old error meanwhile.
        await Assert.That(panel.Entries[1].IsFailed).IsFalse();

        _builder.QueueActivity.ClearAll();

        await Assert.That(panel.Entries.Select(row => row.StatusText)).IsEquivalentTo(
            ["Queued", "Failed", "Queued"],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ThePanel_StopsFollowingTheActivity_WhenDisposed()
    {
        _builder.Queue.With(Entry(1));
        var panel = _builder.Build().Queue;
        await panel.LoadAsync();

        panel.Dispose();
        _builder.QueueActivity.Set([Entry(1).Key], QueueEntryActivity.Downloading);

        await Assert.That(panel.Entries.Single().StatusText).IsEqualTo("Queued");
    }
}