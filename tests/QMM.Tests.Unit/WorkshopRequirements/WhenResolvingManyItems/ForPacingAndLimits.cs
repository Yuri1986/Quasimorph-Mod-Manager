using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;
using QMM.Core.WorkshopRequirements.Services;

namespace QMM.Tests.Unit.WorkshopRequirements.WhenResolvingManyItems;

public class ForPacingAndLimits
{
    private readonly IWorkshopRequiredItemsClient _client = Substitute.For<IWorkshopRequiredItemsClient>();
    private readonly List<ulong> _asked = [];

    public ForPacingAndLimits()
    {
        _client.GetAsync(Arg.Any<ulong>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var id = call.Arg<ulong>();
            _asked.Add(id);
            return id == 666 ? WorkshopRequiredItemsLookup.RateLimited(id) : WorkshopRequiredItemsLookup.Found(id, []);
        });
    }

    private WorkshopRequiredItemsResolver Resolver(WorkshopRequirementsOptions options, TimeProvider? time = null) =>
        new(_client, options, time ?? TimeProvider.System, NullLogger<WorkshopRequiredItemsResolver>.Instance);

    [Test]
    public async Task EachItemIsAskedOnce_InOrder()
    {
        var lookups = await Resolver(new() { DelayBetweenPages = TimeSpan.Zero }).ResolveAsync([1, 2, 1, 3]);

        await Assert.That(_asked).IsEquivalentTo([1UL, 2UL, 3UL], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(lookups.Select(lookup => lookup.Id)).IsEquivalentTo([1UL, 2UL, 3UL], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task AfterTheFirstRateLimit_NoMorePagesAreAsked_AndTheRestStayRateLimited()
    {
        var lookups = await Resolver(new() { DelayBetweenPages = TimeSpan.Zero }).ResolveAsync([1, 666, 2, 3]);

        await Assert.That(_asked).IsEquivalentTo([1UL, 666UL], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(lookups.Select(lookup => lookup.Status)).IsEquivalentTo(
            [
                WorkshopRequiredItemsStatus.Found,
                WorkshopRequiredItemsStatus.RateLimited,
                WorkshopRequiredItemsStatus.RateLimited,
                WorkshopRequiredItemsStatus.RateLimited,
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task PastTheLimit_TheRestStayUnknown_WithoutRequests()
    {
        var lookups = await Resolver(new() { DelayBetweenPages = TimeSpan.Zero, MaxPagesPerCheck = 2 }).ResolveAsync([1, 2, 3]);

        await Assert.That(_asked.Count).IsEqualTo(2);
        await Assert.That(lookups[2].Status).IsEqualTo(WorkshopRequiredItemsStatus.Unknown);
        await Assert.That(lookups[2].Error).IsEqualTo(WorkshopRequiredItemsResolver.TooManyPagesError);
    }

    [Test]
    public async Task ThePagesArePaced()
    {
        var time = new FakeTimeProvider();

        var running = Resolver(new(), time).ResolveAsync([1, 2]);
        await Assert.That(_asked.Count).IsEqualTo(1);

        time.Advance(TimeSpan.FromMilliseconds(499));
        await Assert.That(_asked.Count).IsEqualTo(1);

        time.Advance(TimeSpan.FromMilliseconds(1));
        var lookups = await running;

        await Assert.That(_asked.Count).IsEqualTo(2);
        await Assert.That(lookups.Count).IsEqualTo(2);
    }
}