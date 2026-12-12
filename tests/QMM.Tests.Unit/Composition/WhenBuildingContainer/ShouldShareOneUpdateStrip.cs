using Microsoft.Extensions.DependencyInjection;

using QMM.App.ModUpdates.Abstractions;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Queue.ViewModels;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldShareOneUpdateStrip : ContainerTestBase
{
    [Test]
    public async Task BehindTheWorkflowsAndTheQueuePanelsInterfaces()
    {
        using var services = Build();
        var strip = services.GetRequiredService<UpdateStripViewModel>();

        await Assert.That(services.GetRequiredService<IUpdateStrip>()).IsSameReferenceAs(strip);
        await Assert.That(services.GetRequiredService<IUpdateStripTiles>()).IsSameReferenceAs(strip);
        await Assert.That(services.GetRequiredService<DownloadQueueViewModel>().Updates).IsSameReferenceAs(strip);
    }
}