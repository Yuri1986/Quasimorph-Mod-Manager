using Microsoft.Extensions.DependencyInjection;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveLibrary : ContainerTestBase
{
    [Test]
    public async Task WithASharedStateStore()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IModScanner>()).IsTypeOf<ModScanner>();
        await Assert.That(services.GetRequiredService<IModProblemDetector>()).IsTypeOf<ModProblemDetector>();
        await Assert.That(services.GetRequiredService<IFolderNameSanitizer>()).IsTypeOf<FolderNameSanitizer>();
        await Assert.That(services.GetRequiredService<IModStateStore>())
            .IsSameReferenceAs(services.GetRequiredService<IModStateStore>());
    }
}