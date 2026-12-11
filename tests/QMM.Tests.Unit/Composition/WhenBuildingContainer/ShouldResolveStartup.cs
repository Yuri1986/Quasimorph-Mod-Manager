using Microsoft.Extensions.DependencyInjection;

using QMM.App.Setup.Abstractions;
using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Services;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveStartup : ContainerTestBase
{
    [Test]
    public async Task WithTheStartupStepsInTheirFixedOrder()
    {
        using var services = Build();

        var steps = services.GetServices<IStartupStep>().Select(step => step.GetType()).ToList();

        // Spec "Startup sequence": the clean-up, the Inactive list order, the library scan, the mod lists, the queue, then
        // the sequence.
        await Assert.That(steps).IsEquivalentTo(
            [
                typeof(InstallCleanupStartupStep),
                typeof(InactiveSortStartupStep),
                typeof(LibraryStartupStep),
                typeof(ModListsStartupStep),
                typeof(DownloadQueueStartupStep),
                typeof(StartupSequenceStep),
            ],
            CollectionOrdering.Matching);
    }

    [Test]
    public async Task WithTheWizardFollowUp_DespiteTheStepsLeadingBackToTheWizard()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IStartupCoordinator>()).IsTypeOf<StartupCoordinator>();
        await Assert.That(services.GetRequiredService<IFirstRunWizardFollowUp>()).IsTypeOf<FirstRunWizardFollowUp>();
        await Assert.That(services.GetRequiredService<IFirstRunWizardOpener>()).IsNotNull();
    }
}