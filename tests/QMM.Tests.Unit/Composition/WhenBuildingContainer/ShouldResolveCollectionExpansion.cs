using Microsoft.Extensions.DependencyInjection;

using QMM.App.Queue.Abstractions;
using QMM.App.Queue.Services;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Services;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveCollectionExpansion : ContainerTestBase
{
    [Test]
    public async Task WithTheAddToQueueWorkflowThatUsesIt()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IWorkshopCollectionExpander>()).IsTypeOf<WorkshopCollectionExpander>();
        await Assert.That(services.GetRequiredService<IAddToQueueWorkflow>()).IsTypeOf<AddToQueueWorkflow>();
    }
}