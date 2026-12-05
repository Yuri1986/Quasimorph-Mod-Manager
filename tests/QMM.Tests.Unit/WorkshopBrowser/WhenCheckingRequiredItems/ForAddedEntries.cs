using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.WorkshopBrowser.Services;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Services;
using QMM.Core.Queue.Models;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopRequirements.Models;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.WorkshopBrowser.Services;
using QMM.Tests.Common.WorkshopRequirements.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenCheckingRequiredItems;

/// <summary>
/// Issue #39: items added by ID or from a collection get the Required items offer from their pages read over HTTP.
/// </summary>
public class ForAddedEntries
{
    private static readonly WorkshopRequiredItem Base = new(1001, "Base Library");
    private static readonly WorkshopRequiredItem Extra = new(1002, "Extra");

    private readonly ScriptedWorkshopRequiredItemsResolver _resolver = new();
    private readonly FakeInstalledWorkshopItems _installed = new();
    private readonly FakeDownloadQueue _queue = new();
    private readonly RecordingDialogService _dialogs = new();
    private readonly ScriptedAddToQueueWorkflow _add = new() { Notice = "Added 1 to the queue." };

    private static QueueEntry Entry(ulong id, string title) => new(new WorkshopModSource(id), title, null, DateTimeOffset.UnixEpoch);

    private RequiredItemsCheck Check() => new(
        _resolver,
        new RequiredItemsOffer(_installed, _queue, _dialogs, _add),
        new OperationTracker(),
        NullLogger<RequiredItemsCheck>.Instance);

    [Test]
    public async Task TheAddedItemsPages_AreRead_AndTheirMissingItemsOfferedTogether()
    {
        _resolver.With(1, Base).With(2, Base, Extra).With(3);
        _dialogs.Answer(true);

        var notice = await Check().CheckAsync([Entry(1, "Patch A"), Entry(2, "Patch B"), Entry(3, "Plain")]);

        await Assert.That(_resolver.Requests.Single()).IsEquivalentTo([1UL, 2UL, 3UL]);
        var question = _dialogs.Shown.Single().Message!;
        await Assert.That(question).StartsWith("Patch A and Patch B need these Workshop items");
        await Assert.That(question).Contains("Base Library (1001)");
        await Assert.That(question).Contains("Extra (1002)");
        await Assert.That(_add.Inputs.Single().Select(input => input.WorkshopId)).IsEquivalentTo(new ulong?[] { 1001, 1002 });
        await Assert.That(notice).IsEqualTo("Added 1 to the queue.");
    }

    [Test]
    public async Task ARequiredItemThatWasAddedToo_IsNotOffered()
    {
        _resolver.With(1, Base);

        var notice = await Check().CheckAsync([Entry(1, "Patch"), Entry(Base.Id, Base.Title)]);

        await Assert.That(_dialogs.Shown).IsEmpty();
        await Assert.That(notice).IsNull();
    }

    [Test]
    public async Task KnownLists_AreUsed_WithoutReadingThePage()
    {
        _dialogs.Answer(false);
        var known = new Dictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> { [1] = [Base] };

        _ = await Check().CheckAsync([Entry(1, "Patch")], known);

        await Assert.That(_resolver.Requests).IsEmpty();
        await Assert.That(_dialogs.Shown.Single().Message!).Contains("Base Library (1001)");
    }

    [Test]
    public async Task UnknownPages_AreNeverNoRequirements_ButANotice()
    {
        _resolver.Lookups[1] = WorkshopRequiredItemsLookup.RateLimited(1);
        _resolver.Lookups[2] = WorkshopRequiredItemsLookup.Unknown(2, "HTTP 502");

        var notice = await Check().CheckAsync([Entry(1, "A"), Entry(2, "B")]);

        await Assert.That(_dialogs.Shown).IsEmpty();
        await Assert.That(notice).IsEqualTo("Couldn't check the required items of 2 mods; their Workshop pages list them.");
    }

    [Test]
    public async Task NothingAdded_ReadsNothing()
    {
        var notice = await Check().CheckAsync([]);

        await Assert.That(_resolver.Requests).IsEmpty();
        await Assert.That(notice).IsNull();
    }
}