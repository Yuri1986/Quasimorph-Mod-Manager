using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.SelfUpdate.Services;
using QMM.App.Startup.Models;
using QMM.Core.GitHub.Abstractions;

using Velopack.Sources;

namespace QMM.Tests.Unit.SelfUpdate.WhenChoosingTheUpdateFeed;

public class ForUrlFeed
{
    [Test]
    [Arguments("http://localhost:8080/feed/")]
    [Arguments("https://example.org/qmm/feed")]
    public async Task UsesAWebSource(string url)
    {
        var factory = new VelopackUpdateSourceFactory(StartupOptions.Default with { UpdateFeed = url }, Substitute.For<IGitHubTokenStore>(), new FakeLogger<VelopackUpdateSourceFactory>());

        var source = factory.Create(includePrereleases: false);

        await Assert.That(source).IsTypeOf<SimpleWebSource>();
    }
}