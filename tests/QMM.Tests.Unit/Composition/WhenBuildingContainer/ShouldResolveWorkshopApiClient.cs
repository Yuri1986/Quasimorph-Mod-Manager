using Microsoft.Extensions.DependencyInjection;

using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Services;
using QMM.Core.WorkshopRequirements.Abstractions;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveWorkshopApiClient : ContainerTestBase
{
    [Test]
    public async Task AsATransient()
    {
        using var services = Build();

        var client = services.GetRequiredService<IWorkshopApiClient>();

        await Assert.That(client).IsTypeOf<WorkshopApiClient>();
        await Assert.That(services.GetRequiredService<IWorkshopApiClient>()).IsNotSameReferenceAs(client);
    }

    [Test]
    public async Task WithTransientHttpParts()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IWorkshopApiTransport>())
            .IsNotSameReferenceAs(services.GetRequiredService<IWorkshopApiTransport>());
        await Assert.That(services.GetRequiredService<IWorkshopRequiredItemsClient>())
            .IsNotSameReferenceAs(services.GetRequiredService<IWorkshopRequiredItemsClient>());
    }
}