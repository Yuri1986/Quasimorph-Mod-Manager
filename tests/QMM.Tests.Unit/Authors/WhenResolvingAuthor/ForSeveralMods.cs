using Microsoft.Extensions.Logging;

using NSubstitute;

using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.Authors.WhenResolvingAuthor;

/// <summary>
/// The Inactive list's author sort asks for many mods at once: one details call for all their Workshop items, one
/// profile read per creator, and the answers in the mods' order.
/// </summary>
public class ForSeveralMods : AuthorResolverTestBase
{
    private const ulong OtherCreator = 76561197960287931;

    [Test]
    public async Task TheWorkshopItems_AreAskedInOneCall_AndEachCreatorOnce()
    {
        Workshop.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>([Item(1, CreatorId), Item(2, CreatorId), Item(3, OtherCreator), Item(4, null)]));
        Profiles.GetPersonaNameAsync(CreatorId, Arg.Any<CancellationToken>()).Returns("Rabscuttle");
        Profiles.GetPersonaNameAsync(OtherCreator, Arg.Any<CancellationToken>()).Returns((string?)null);
        var gitHub = Fixture.Mod("QM_SortToTabs", "QM_SortToTabs", new GitHubModSource("NBKRedSpy", "QM_SortToTabs", "*.zip", "v1", null, IncludePrerelease: false));

        var lookups = await CreateResolver().ResolveAllAsync([Mod(1), gitHub, Mod(2), Mod(3), Mod(4)]);

        await Assert.That(lookups.Select(lookup => (lookup.Author?.Name, lookup.Status))).IsEquivalentTo(
            [
                ("Rabscuttle", ModAuthorLookupStatus.Answered),
                ("NBKRedSpy", ModAuthorLookupStatus.Answered),
                ("Rabscuttle", ModAuthorLookupStatus.Answered),
                (null, ModAuthorLookupStatus.Failed),
                (null, ModAuthorLookupStatus.Answered),
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Workshop.Received(1).GetDetailsAsync(
            Arg.Is<IEnumerable<ulong>>(ids => ids.SequenceEqual(new ulong[] { 1, 2, 3, 4 })),
            Arg.Any<CancellationToken>());
        await Profiles.Received(1).GetPersonaNameAsync(CreatorId, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AuthorsKnownFromEarlier_AreNotAskedAgain()
    {
        Workshop.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>([Item(1, CreatorId)]));
        Profiles.GetPersonaNameAsync(CreatorId, Arg.Any<CancellationToken>()).Returns("Rabscuttle");
        var resolver = CreateResolver();
        await resolver.ResolveAsync(Mod(1));
        Workshop.ClearReceivedCalls();

        var lookups = await resolver.ResolveAllAsync([Mod(1)]);

        await Assert.That(lookups.Single().Author?.Name).IsEqualTo("Rabscuttle");
        await Workshop.DidNotReceiveWithAnyArgs().GetDetailsAsync(default!, default);
    }

    [Test]
    public async Task AFailedSteamCall_FallsBackToEachManifestsAuthor_AsFailures()
    {
        Workshop.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>(
                new WorkshopApiError(WorkshopApiErrorKind.Network, "Couldn't reach Steam.")));
        var withAuthor = Mod(1);
        withAuthor = withAuthor with { Manifest = withAuthor.Manifest with { Manifest = withAuthor.Manifest.Manifest! with { Author = "Someone" } } };

        var lookups = await CreateResolver().ResolveAllAsync([withAuthor, Mod(2)]);

        // CS-D4: the resolver handles the failure, so it logs it (the transport logs it only at Debug).
        var warning = Log.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Warning);
        await Assert.That(warning.Message).Contains("Couldn't reach Steam.");
        await Assert.That(warning.GetStructuredStateValue("Kind")).IsEqualTo(nameof(WorkshopApiErrorKind.Network));

        await Assert.That(lookups).IsEquivalentTo(
            [
                new ModAuthorLookup(new ModAuthor("Someone", null), ModAuthorLookupStatus.Failed),
                new ModAuthorLookup(null, ModAuthorLookupStatus.Failed),
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    private InstalledMod Mod(ulong id) => Fixture.Mod($"{id} Mod", $"Mod{id}", new WorkshopModSource(id));

    private static WorkshopItemLookup Item(ulong id, ulong? creator) =>
        new(id, WorkshopItemStatus.Ok, new WorkshopItemDetails(id, $"Mod {id}", DateTimeOffset.UnixEpoch, creator), WorkshopApiOptions.QuasimorphAppId);
}