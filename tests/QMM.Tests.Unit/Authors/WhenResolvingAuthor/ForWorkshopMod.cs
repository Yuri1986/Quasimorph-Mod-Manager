using NSubstitute;

using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.Authors.WhenResolvingAuthor;

/// <summary>
/// A Workshop mod's author is the item's creator: the persona name from their Steam profile and a link to it.
/// </summary>
public class ForWorkshopMod : AuthorResolverTestBase
{
    [Test]
    public async Task TheCreatorsPersonaName_AndProfileAreShown()
    {
        SteamAnswers(Item(CreatorId));
        Profiles.GetPersonaNameAsync(CreatorId, Arg.Any<CancellationToken>()).Returns("Rabscuttle");

        var author = (await CreateResolver().ResolveAsync(WorkshopMod())).Author;

        await Assert.That(author).IsEqualTo(
            new ModAuthor("Rabscuttle", new Uri("https://steamcommunity.com/profiles/76561197960287930")));
        await Workshop.Received(1).GetDetailsAsync(
            Arg.Is<IEnumerable<ulong>>(ids => ids.SequenceEqual(new[] { WorkshopId })),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ABannedItem_StillNamesItsCreator()
    {
        SteamAnswers(Item(CreatorId, WorkshopItemStatus.Banned));
        Profiles.GetPersonaNameAsync(CreatorId, Arg.Any<CancellationToken>()).Returns("Rabscuttle");

        var author = (await CreateResolver().ResolveAsync(WorkshopMod())).Author;

        await Assert.That(author?.Name).IsEqualTo("Rabscuttle");
    }

    [Test]
    public async Task AnAuthorReadInFull_IsNotAskedForAgain()
    {
        SteamAnswers(Item(CreatorId));
        Profiles.GetPersonaNameAsync(CreatorId, Arg.Any<CancellationToken>()).Returns("Rabscuttle");
        var resolver = CreateResolver();

        await resolver.ResolveAsync(WorkshopMod());
        var again = await resolver.ResolveAsync(WorkshopMod());

        await Assert.That(again).IsEqualTo(new ModAuthorLookup(
            new ModAuthor("Rabscuttle", new Uri("https://steamcommunity.com/profiles/76561197960287930")),
            ModAuthorLookupStatus.Answered));
        await Workshop.Received(1).GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>());
        await Profiles.Received(1).GetPersonaNameAsync(CreatorId, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AnUnreadableProfile_GivesTheLinkWithoutAName_AsAFailure_AndIsAskedAgainNextTime()
    {
        SteamAnswers(Item(CreatorId));
        Profiles.GetPersonaNameAsync(CreatorId, Arg.Any<CancellationToken>()).Returns((string?)null);
        var resolver = CreateResolver();

        var lookup = await resolver.ResolveAsync(WorkshopMod());
        await resolver.ResolveAsync(WorkshopMod());

        await Assert.That(lookup).IsEqualTo(new ModAuthorLookup(
            new ModAuthor(null, new Uri("https://steamcommunity.com/profiles/76561197960287930")),
            ModAuthorLookupStatus.Failed));
        await Profiles.Received(2).GetPersonaNameAsync(CreatorId, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AFailedSteamCall_FallsBackToTheManifestsAuthor_AsAFailure()
    {
        Workshop.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>(
                new WorkshopApiError(WorkshopApiErrorKind.Network, "Couldn't reach Steam.")));

        var withAuthor = await CreateResolver().ResolveAsync(WorkshopMod(author: "Someone"));
        var withoutAuthor = await CreateResolver().ResolveAsync(WorkshopMod());

        await Assert.That(withAuthor).IsEqualTo(new ModAuthorLookup(new ModAuthor("Someone", null), ModAuthorLookupStatus.Failed));
        await Assert.That(withoutAuthor).IsEqualTo(new ModAuthorLookup(null, ModAuthorLookupStatus.Failed));
        await Profiles.DidNotReceiveWithAnyArgs().GetPersonaNameAsync(default, default);
    }

    [Test]
    public async Task AnItemWithoutACreator_OrNotOnTheWorkshop_IsUnknown_AsAnAnswer()
    {
        SteamAnswers(Item(null));
        var noCreator = await CreateResolver().ResolveAsync(WorkshopMod());

        SteamAnswers(new WorkshopItemLookup(WorkshopId, WorkshopItemStatus.Unavailable, null, null));
        var unavailable = await CreateResolver().ResolveAsync(WorkshopMod());

        await Assert.That(noCreator).IsEqualTo(new ModAuthorLookup(null, ModAuthorLookupStatus.Answered));
        await Assert.That(unavailable).IsEqualTo(new ModAuthorLookup(null, ModAuthorLookupStatus.Answered));
    }

    [Test]
    public async Task TheCallersCancellation_IsNotSwallowed()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        Workshop.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), cancelled.Token)
            .Returns<Task<WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>>>(_ => throw new OperationCanceledException(cancelled.Token));

        await Assert.That(async () => await CreateResolver().ResolveAsync(WorkshopMod(), cancelled.Token))
            .Throws<OperationCanceledException>();
    }

    private InstalledMod WorkshopMod(string? author = null)
    {
        var mod = Fixture.Mod("3348894966 Double Backpack Size", "DoubleBackpackSize", new WorkshopModSource(WorkshopId));
        return author is null
            ? mod
            : mod with { Manifest = mod.Manifest with { Manifest = mod.Manifest.Manifest! with { Author = author } } };
    }
}