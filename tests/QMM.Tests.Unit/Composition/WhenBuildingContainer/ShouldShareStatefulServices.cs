using Microsoft.Extensions.DependencyInjection;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Http.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldShareStatefulServices : ContainerTestBase
{
    [Test]
    public async Task AsSingletons()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IAppDataPaths>())
            .IsSameReferenceAs(services.GetRequiredService<IAppDataPaths>());
        await Assert.That(services.GetRequiredService<IVersionProvider>())
            .IsSameReferenceAs(services.GetRequiredService<IVersionProvider>());
        await Assert.That(services.GetRequiredService<IUserAgent>())
            .IsSameReferenceAs(services.GetRequiredService<IUserAgent>());
        await Assert.That(services.GetRequiredService<ISettingsCatalog>())
            .IsSameReferenceAs(services.GetRequiredService<ISettingsCatalog>());
    }
}