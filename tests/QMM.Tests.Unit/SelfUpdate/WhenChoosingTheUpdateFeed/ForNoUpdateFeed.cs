using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.SelfUpdate.Services;
using QMM.App.Startup.Models;
using QMM.Core.GitHub.Abstractions;

using Velopack.Sources;

namespace QMM.Tests.Unit.SelfUpdate.WhenChoosingTheUpdateFeed;

public class ForNoUpdateFeed
{
    [Test]
    public async Task UsesGitHub_AndLogsNoWarning()
    {
        var logger = new FakeLogger<VelopackUpdateSourceFactory>();
        var factory = new VelopackUpdateSourceFactory(StartupOptions.Default, Substitute.For<IGitHubTokenStore>(), logger);

        var source = factory.Create(includePrereleases: true);

        await Assert.That(source).IsTypeOf<GithubSource>();
        await Assert.That(logger.Collector.GetSnapshot().Any(entry => entry.Level >= LogLevel.Warning)).IsFalse();
    }
}