using Microsoft.Extensions.DependencyInjection;

using QMM.App.Operations.Abstractions;
using QMM.App.Operations.ViewModels;
using QMM.Core.Operations.Abstractions;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveOperationGuard : ContainerTestBase
{
    [Test]
    public async Task WithItsParts()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IOperationGuard>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IOperationPreflight>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IOperationRequirementsCatalogue>()).IsNotNull();
    }

    [Test]
    public async Task SharingTheStatefulOnes()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IOperationTracker>())
            .IsSameReferenceAs(services.GetRequiredService<IOperationTracker>());
        await Assert.That(services.GetRequiredService<OperationMarkersViewModel>())
            .IsSameReferenceAs(services.GetRequiredService<OperationMarkersViewModel>());
        await Assert.That(services.GetRequiredService<ISetupStatusMonitor>())
            .IsSameReferenceAs(services.GetRequiredService<ISetupStatusMonitor>());
    }
}