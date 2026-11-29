using Microsoft.Extensions.DependencyInjection;

using QMM.App.Import.Abstractions;
using QMM.App.Import.Services;
using QMM.App.Import.ViewModels;
using QMM.Core.Archives.Abstractions;
using QMM.Core.Archives.Models;
using QMM.Core.Import.Abstractions;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveImport : ContainerTestBase
{
    [Test]
    public async Task WithTheSpecCapsAndASharedImportViewModel()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IArchiveExtractor>()).IsNotNull();
        await Assert.That(services.GetRequiredService<ArchiveLimits>()).IsEqualTo(ArchiveLimits.Default);
        await Assert.That(services.GetRequiredService<IImportPreparer>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IImportModSourceFactory>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IModImportWorkflow>()).IsTypeOf<ModImportWorkflow>();
        await Assert.That(services.GetRequiredService<ITrustNotice>()).IsTypeOf<SettingsTrustNotice>();
        await Assert.That(services.GetRequiredService<ModImportViewModel>())
            .IsSameReferenceAs(services.GetRequiredService<ModImportViewModel>());
    }
}