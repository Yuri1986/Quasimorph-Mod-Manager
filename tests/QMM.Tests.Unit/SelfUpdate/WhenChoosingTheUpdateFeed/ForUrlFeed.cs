using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.SelfUpdate.Services;
using QMM.App.Startup.Models;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Services;
using QMM.Core.Library.Services;
using QMM.Core.SelfUpdate.Services;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Services;
using QMM.Core.Workshop.Services;

using Velopack.Sources;

namespace QMM.Tests.Unit.SelfUpdate.WhenChoosingTheUpdateFeed;

public class ForUrlFeed
{
    [Test]
    [Arguments("http://localhost:8080/feed/")]
    [Arguments("https://example.org/qmm/feed")]
    public async Task UsesAWebSource(string url)
    {
        var factory = new VelopackUpdateSourceFactory(StartupOptions.Default with { UpdateFeed = url }, Substitute.For<IGitHubTokenStore>(), new UpdateChannelPolicy(), new SemanticVersionComparer(), new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()), new FakeLogger<VelopackUpdateSourceFactory>());

        var source = factory.Create(QmmUpdateChannel.Stable);

        await Assert.That(source).IsTypeOf<SimpleWebSource>();
    }
}