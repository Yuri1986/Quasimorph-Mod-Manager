using Microsoft.Extensions.DependencyInjection;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.App.Shell.ViewModels;
using QMM.App.Threading.Abstractions;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveAppShell : ContainerTestBase
{
    [Test]
    public async Task WithTheMainWindowViewModel()
    {
        using var services = Build();

        var viewModel = services.GetRequiredService<MainWindowViewModel>();

        await Assert.That(viewModel.LogPane).IsSameReferenceAs(services.GetRequiredService<LogPaneViewModel>());
        await Assert.That(viewModel.SetupBanner).IsSameReferenceAs(services.GetRequiredService<SetupBannerViewModel>());
    }

    [Test]
    public async Task WithDialogsWindowsAndPickers()
    {
        using var services = Build();

        await Assert.That(services.GetService<IDialogService>()).IsNotNull();
        await Assert.That(services.GetService<IWindowService>()).IsNotNull();
        await Assert.That(services.GetService<IFilePickerService>()).IsNotNull();
        await Assert.That(services.GetService<IUiDispatcher>()).IsNotNull();
        await Assert.That(services.GetService<IStartupStatusNotes>()).IsNotNull();
    }

    [Test]
    public async Task SharingTheStatusNotes()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IStatusNotes>())
            .IsSameReferenceAs(services.GetRequiredService<IStatusNotes>());
    }
}