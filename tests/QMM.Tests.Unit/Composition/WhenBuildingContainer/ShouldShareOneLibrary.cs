using Microsoft.Extensions.DependencyInjection;

using QMM.App.Library.Abstractions;
using QMM.App.Library.ViewModels;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldShareOneLibrary : ContainerTestBase
{
    [Test]
    public async Task BehindItsNarrowInterfaces()
    {
        using var services = Build();
        var library = services.GetRequiredService<LibraryViewModel>();

        await Assert.That(services.GetRequiredService<ILibraryState>()).IsSameReferenceAs(library);
        await Assert.That(services.GetRequiredService<ILibraryCommands>()).IsSameReferenceAs(library);
        await Assert.That(services.GetRequiredService<LibraryViewModel>()).IsSameReferenceAs(library);
    }
}