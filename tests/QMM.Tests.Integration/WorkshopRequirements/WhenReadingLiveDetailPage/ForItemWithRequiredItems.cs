using Microsoft.Extensions.DependencyInjection;

using QMM.Core.DependencyInjection;
using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Models;

namespace QMM.Tests.Integration.WorkshopRequirements.WhenReadingLiveDetailPage;

/// <summary>
/// Against the real Workshop page (nightly): the item the weekly markup check uses lists required items. Steam's
/// rate limit is a skip, not a failure.
/// </summary>
[Category("Live")]
public class ForItemWithRequiredItems
{
    private const ulong ItemWithRequiredItems = 3842888790;

    [Test]
    public async Task ThePageListsRequiredItems()
    {
        var services = new ServiceCollection();
        services.AddQmmCore();
        services.AddQmmWorkshop();
        services.AddQmmWorkshopRequirements();
        using var provider = services.BuildServiceProvider();

        var lookup = await provider.GetRequiredService<IWorkshopRequiredItemsClient>().GetAsync(ItemWithRequiredItems);

        Skip.When(lookup.Status == WorkshopRequiredItemsStatus.RateLimited, "Steam answered \"too many requests\".");
        await Assert.That(lookup.Status).IsEqualTo(WorkshopRequiredItemsStatus.Found);
        await Assert.That(lookup.Items).IsNotEmpty();
    }
}