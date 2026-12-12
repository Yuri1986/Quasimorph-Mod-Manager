using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Services;
using QMM.Core.GitHub.Services;
using QMM.Core.Library.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.Authors.WhenResolvingAuthor;

/// <summary>
/// The real resolver with the real Workshop and GitHub resolvers, over a substitute Steam Web API client and Steam
/// profile client.
/// </summary>
public abstract class AuthorResolverTestBase
{
    protected const ulong WorkshopId = 3348894966;

    protected const ulong CreatorId = 76561197960287930;

    protected IWorkshopApiClient Workshop { get; } = Substitute.For<IWorkshopApiClient>();

    protected ISteamProfileClient Profiles { get; } = Substitute.For<ISteamProfileClient>();

    protected LibraryFixture Fixture { get; } = new();

    protected FakeLogger<WorkshopAuthorResolver> Log { get; } = new();

    protected ModAuthorResolver CreateResolver() =>
        new(
        [
            new WorkshopAuthorResolver(Workshop, Profiles, new WorkshopAddresses(), Log),
            new GitHubAuthorResolver(new ModPageLinks(new WorkshopAddresses(), new GitHubUrls())),
        ]);

    /// <summary>
    /// Steam answers the details request with <paramref name="lookup" />.
    /// </summary>
    protected void SteamAnswers(WorkshopItemLookup lookup) =>
        Workshop.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>([lookup]));

    /// <summary>
    /// A Quasimorph item with <paramref name="creator" /> as its author.
    /// </summary>
    protected static WorkshopItemLookup Item(ulong? creator, WorkshopItemStatus status = WorkshopItemStatus.Ok) =>
        new(
            WorkshopId,
            status,
            new WorkshopItemDetails(WorkshopId, "Double Backpack Size", DateTimeOffset.UnixEpoch, creator));
}