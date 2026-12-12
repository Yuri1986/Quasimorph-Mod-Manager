using Microsoft.Extensions.DependencyInjection;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Services;
using QMM.App.WorkshopBrowser.ViewModels;
using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;

using QMM.Core.WorkshopRequirements.Abstractions;
using QMM.Core.WorkshopRequirements.Services;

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
        await Assert.That(services.GetRequiredService<WebViewEnginePlatform>().MissingEngineHint).IsNotEmpty();
        await Assert.That(services.GetRequiredService<IWorkshopWebViewFactory>()).IsTypeOf<NativeWorkshopWebViewFactory>();
        await Assert.That(services.GetRequiredService<IWebViewEngineProbe>()).IsTypeOf<NativeWebViewEngineProbe>();
        await Assert.That(services.GetRequiredService<IWebViewEngineCheck>()).IsTypeOf<WebViewEngineCheck>();
        await Assert.That(services.GetRequiredService<IWorkshopPageActions>()).IsTypeOf<WorkshopPageActions>();
        await Assert.That(services.GetRequiredService<IWorkshopScriptRunner>()).IsTypeOf<WorkshopScriptRunner>();
        await Assert.That(services.GetRequiredService<IWorkshopBrowserOpener>()).IsTypeOf<WorkshopBrowserOpener>();
        await Assert.That(services.GetRequiredService<IWorkshopPageStateScript>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IWorkshopScriptSource>()).IsTypeOf<FileWorkshopScriptSource>();
        await Assert.That(services.GetRequiredService<IWorkshopScriptSource>())
            .IsSameReferenceAs(services.GetRequiredService<IWorkshopScriptSource>());
        await Assert.That(services.GetRequiredService<IWorkshopScriptVersionReader>()).IsTypeOf<WorkshopScriptVersionReader>();
        await Assert.That(services.GetRequiredService<WorkshopScriptLocation>().Path)
            .EndsWith(Path.Combine("Assets", "workshop.js"));
        await Assert.That(services.GetRequiredService<IWorkshopPageScriptHost>())
            .IsSameReferenceAs(services.GetRequiredService<IWorkshopPageScriptHost>());
        await Assert.That(services.GetRequiredService<IInstalledWorkshopItems>()).IsTypeOf<LibraryInstalledWorkshopItems>();
        await Assert.That(services.GetRequiredService<IRequiredItemsOffer>()).IsTypeOf<RequiredItemsOffer>();
        await Assert.That(services.GetRequiredService<IRequiredItemsCheck>()).IsTypeOf<RequiredItemsCheck>();
        await Assert.That(services.GetRequiredService<IWorkshopRequiredItemsResolver>()).IsTypeOf<WorkshopRequiredItemsResolver>();
        await Assert.That(services.GetRequiredService<WorkshopBrowserViewModel>())
            .IsSameReferenceAs(services.GetRequiredService<WorkshopBrowserViewModel>());
    }
}