using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using QMM.App.Logging.Abstractions;
using QMM.Core.Logging.Abstractions;

using Serilog.Extensions.Logging;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveLogging : ContainerTestBase
{
    [Test]
    public async Task WithSerilogAsTheOnlyProvider()
    {
        using var services = Build();

        var providers = services.GetServices<ILoggerProvider>().ToList();

        await Assert.That(providers.Count).IsEqualTo(1);
        await Assert.That(providers[0]).IsTypeOf<SerilogLoggerProvider>();
    }

    [Test]
    public async Task SharingTheFeedAndSession()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<ILogFeed>())
            .IsSameReferenceAs(services.GetRequiredService<ILogFeedWriter>());
        await Assert.That(services.GetRequiredService<ILogSession>())
            .IsSameReferenceAs(services.GetRequiredService<ILogSession>());
        await Assert.That(services.GetService<ILoggingStartup>()).IsNotNull();
        await Assert.That(services.GetService<IUnhandledExceptionLogger>()).IsNotNull();
    }
}