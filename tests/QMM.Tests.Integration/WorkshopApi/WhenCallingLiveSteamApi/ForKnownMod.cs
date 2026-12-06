using Microsoft.Extensions.DependencyInjection;

using QMM.Core.DependencyInjection;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Integration.WorkshopApi.WhenCallingLiveSteamApi;

/// <summary>
/// Against the real Steam Web API (nightly). Checks that the answer shape the fixtures assume still holds.
/// </summary>
[Category("Live")]
public class ForKnownMod
{
    private const ulong DoubleBackpackSize = 3348894966;

    [Test]
    public async Task DetailsAreAQuasimorphItemWithTitleAndUpdateTime()
    {
        using var services = BuildServices();

        var result = await services.GetRequiredService<IWorkshopApiClient>().GetDetailsAsync([DoubleBackpackSize]);

        await Assert.That(result.Error).IsNull();
        var lookup = result.Value!.Single();
        await Assert.That(lookup.Status).IsEqualTo(WorkshopItemStatus.Ok);
        await Assert.That(lookup.Details!.Title).IsNotEmpty();
        await Assert.That(lookup.Details.ConsumerAppId).IsEqualTo(WorkshopApiOptions.QuasimorphAppId);
        await Assert.That(lookup.Details.TimeUpdated).IsGreaterThan(new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero));
        await Assert.That(lookup.Details.FileSize).IsGreaterThan(0);
    }

    [Test]
    public async Task ASingleItem_IsNotExpandedAsACollection()
    {
        using var services = BuildServices();

        var result = await services.GetRequiredService<IWorkshopApiClient>().GetCollectionChildrenAsync(DoubleBackpackSize);

        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Value!.Status).IsNotEqualTo(WorkshopCollectionStatus.Ok);
    }

    private static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddQmmCore();
        services.AddQmmWorkshopApi();
        return services.BuildServiceProvider();
    }
}