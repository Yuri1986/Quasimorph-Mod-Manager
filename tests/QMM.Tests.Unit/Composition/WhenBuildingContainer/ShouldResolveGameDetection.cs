using Microsoft.Extensions.DependencyInjection;

using QMM.Core.GameDetection.Abstractions;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveGameDetection : ContainerTestBase
{
    [Test]
    public async Task GameAndGameDataLocatorsForTheRunningOS()
    {
        using var services = Build();

        await Assert.That(services.GetService<IGameLocator>()).IsNotNull();
        await Assert.That(services.GetService<IGameDataLocator>()).IsNotNull();
    }
}