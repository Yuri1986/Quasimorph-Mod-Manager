using Microsoft.Extensions.DependencyInjection;

using QMM.App.Installation.Abstractions;
using QMM.App.Installation.Services;
using QMM.App.Removal.Abstractions;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Services;
using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.Removal.Abstractions;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveInstallation : ContainerTestBase
{
    [Test]
    public async Task WithTheDialogResolverAndASharedModPrefsStore()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IModInstaller>()).IsTypeOf<ModInstaller>();
        await Assert.That(services.GetRequiredService<IDuplicateResolver>()).IsTypeOf<DialogDuplicateResolver>();
        await Assert.That(services.GetRequiredService<IModRemover>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IModRemovalWorkflow>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IStartupInstallCleanup>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IModPrefsStore>())
            .IsSameReferenceAs(services.GetRequiredService<IModPrefsStore>());
    }
}