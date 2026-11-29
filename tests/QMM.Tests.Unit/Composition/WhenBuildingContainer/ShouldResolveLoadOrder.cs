using Microsoft.Extensions.DependencyInjection;

using QMM.App.Library.ViewModels;
using QMM.Core.LoadFailures.Abstractions;
using QMM.Core.LoadFailures.Services;
using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.LoadOrder.Services;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveLoadOrder : ContainerTestBase
{
    [Test]
    public async Task AndTheLibraryThatUsesIt()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<ILoadOrderService>()).IsTypeOf<LoadOrderService>();
        await Assert.That(services.GetRequiredService<ILoadOrderSorter>()).IsTypeOf<LoadOrderSorter>();
        await Assert.That(services.GetRequiredService<IPlayerLogReader>()).IsTypeOf<PlayerLogReader>();
        await Assert.That(services.GetRequiredService<LibraryViewModel>()).IsNotNull();
    }
}