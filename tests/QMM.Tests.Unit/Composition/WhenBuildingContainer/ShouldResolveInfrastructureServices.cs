using System.IO.Abstractions;

using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Processes.Abstractions;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Time.Abstractions;
using QMM.Tests.Unit.Storage;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveInfrastructureServices : ContainerTestBase
{
    [Test]
    public async Task FileSystemClockProcessesAndJsonStore()
    {
        using var services = Build();

        await Assert.That(services.GetService<IFileSystem>()).IsNotNull();
        await Assert.That(services.GetService<IClock>()).IsNotNull();
        await Assert.That(services.GetService<IProcessRunner>()).IsNotNull();
        await Assert.That(services.GetService<IProcessStarter>()).IsNotNull();
        await Assert.That(services.GetService<IJsonFileStore<SampleDocument>>()).IsNotNull();
    }
}