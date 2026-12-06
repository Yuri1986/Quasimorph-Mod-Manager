using Microsoft.Extensions.DependencyInjection;

using QMM.App.DependencyInjection;
using QMM.App.Startup.Models;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldNotRegisterDisposablesAsTransient : ContainerTestBase
{
    [Test]
    public async Task ForAnyQmmType()
    {
        var services = new ServiceCollection();
        CompositionRoot.Register(services, StartupOptions.Default, Lifetime);

        var offenders = services
            .Where(d => d.Lifetime == ServiceLifetime.Transient)
            .Select(d => d.ImplementationType ?? d.ServiceType)
            .Where(type => type.Namespace?.StartsWith("QMM.", StringComparison.Ordinal) == true)
            .Where(type => typeof(IDisposable).IsAssignableFrom(type) || typeof(IAsyncDisposable).IsAssignableFrom(type))
            .Select(type => type.FullName)
            .ToList();

        await Assert.That(offenders).IsEmpty();
    }
}