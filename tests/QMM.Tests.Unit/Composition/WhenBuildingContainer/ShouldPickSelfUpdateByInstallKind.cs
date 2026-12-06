using Avalonia.Controls.ApplicationLifetimes;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using NSubstitute;

using QMM.App.DependencyInjection;
using QMM.App.SelfUpdate.Abstractions;
using QMM.App.SelfUpdate.Services;
using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Models;
using QMM.Core.SelfUpdate.Abstractions;
using QMM.Core.SelfUpdate.Services;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldPickSelfUpdateByInstallKind : ContainerTestBase
{
    private static ServiceProvider BuildWith(bool installedByVelopack)
    {
        var manager = Substitute.For<IVelopackUpdateManager>();
        manager.IsInstalled.Returns(installedByVelopack);
        var services = new ServiceCollection();
        CompositionRoot.Register(services, new StartupOptions(false, TempAppData, false), Substitute.For<IClassicDesktopStyleApplicationLifetime>());
        services.Replace(ServiceDescriptor.Singleton(manager));
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    [Test]
    public async Task AVelopackInstall_UpdatesInPlace()
    {
        using var services = BuildWith(installedByVelopack: true);

        await Assert.That(services.GetRequiredService<ISelfUpdateService>()).IsTypeOf<VelopackSelfUpdateService>();
    }

    [Test]
    public async Task AnyOtherCopy_IsNotifyOnly()
    {
        using var services = BuildWith(installedByVelopack: false);

        await Assert.That(services.GetRequiredService<ISelfUpdateService>()).IsTypeOf<NotifyOnlySelfUpdateService>();
    }

    [Test]
    public async Task TheRealContainer_FindsThisTestRunNotInstalled()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IVelopackUpdateManager>().IsInstalled).IsFalse();
        await Assert.That(services.GetRequiredService<ISelfUpdateService>()).IsTypeOf<NotifyOnlySelfUpdateService>();
    }

    [Test]
    public async Task TheStartupStepAndTheMenu_ShareOneWorkflow()
    {
        using var services = Build();

        var startup = services.GetRequiredService<IStartupSelfUpdateCheck>();

        await Assert.That(startup).IsTypeOf<SelfUpdateWorkflow>();
        await Assert.That(services.GetRequiredService<ISelfUpdateWorkflow>()).IsSameReferenceAs(startup);
    }
}