using Microsoft.Extensions.DependencyInjection;

using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Services;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveWorkshopApiClient : ContainerTestBase
{
    [Test]
    public async Task AsASingleton()
    {
        using var services = Build();

        var client = services.GetRequiredService<IWorkshopApiClient>();

        await Assert.That(client).IsTypeOf<WorkshopApiClient>();
        await Assert.That(services.GetRequiredService<IWorkshopApiClient>()).IsSameReferenceAs(client);
    }
}