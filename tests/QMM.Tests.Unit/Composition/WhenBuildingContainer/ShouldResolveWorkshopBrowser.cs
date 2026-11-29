using Microsoft.Extensions.DependencyInjection;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Services;
using QMM.App.WorkshopBrowser.ViewModels;
using QMM.Core.WorkshopBrowser.Abstractions;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveWorkshopBrowser : ContainerTestBase
{
    [Test]
    public async Task WithTheNativeWebView_AndASharedViewModel()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IWorkshopPageClassifier>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IWorkshopNavigationPolicy>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IWorkshopPageMessageParser>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IWebViewEnginePlatform>().MissingEngineHint).IsNotEmpty();
        await Assert.That(services.GetRequiredService<IWorkshopWebViewFactory>()).IsTypeOf<NativeWorkshopWebViewFactory>();
        await Assert.That(services.GetRequiredService<IWebViewEngineProbe>()).IsTypeOf<NativeWebViewEngineProbe>();
        await Assert.That(services.GetRequiredService<IWorkshopBrowserOpener>()).IsTypeOf<WorkshopBrowserOpener>();
        await Assert.That(services.GetRequiredService<WorkshopBrowserViewModel>())
            .IsSameReferenceAs(services.GetRequiredService<WorkshopBrowserViewModel>());
    }
}