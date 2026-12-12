using Microsoft.Extensions.DependencyInjection;

using QMM.App.Game.Abstractions;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Services;
using QMM.App.Settings.ViewModels;
using QMM.App.Setup.Abstractions;
using QMM.App.Setup.ViewModels;
using QMM.Core.GameLaunch.Abstractions;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveSettingsUi : ContainerTestBase
{
    [Test]
    public async Task WithTheRealSettingsWindowOpener()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<ISettingsWindowOpener>()).IsTypeOf<SettingsWindowOpener>();
        await Assert.That(services.GetRequiredService<ISettingsWindowOpener>())
            .IsSameReferenceAs(services.GetRequiredService<ISettingsWindowOpener>());
        await Assert.That(services.GetRequiredService<IFirstRunWizardOpener>())
            .IsSameReferenceAs(services.GetRequiredService<IFirstRunWizardOpener>());
    }

    [Test]
    public async Task WithTheGameActionsAndLauncher()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IGameActions>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IGameLauncher>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IDefaultLaunchCommandProvider>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IFirstRunCheck>()).IsNotNull();
    }

    [Test]
    public async Task WithFactoriesThatCreateBothForms()
    {
        // The forms are created through factories, not registered, so ValidateOnBuild doesn't check their constructor
        // graphs; creating one of each here does.
        using var services = Build();

        using var settingsWindow = services.GetRequiredService<Func<SettingsWindowViewModel>>()();
        using var firstRunWizard = services.GetRequiredService<Func<FirstRunWizardViewModel>>()();

        await Assert.That(settingsWindow).IsNotNull();
        await Assert.That(firstRunWizard).IsNotNull();
    }
}