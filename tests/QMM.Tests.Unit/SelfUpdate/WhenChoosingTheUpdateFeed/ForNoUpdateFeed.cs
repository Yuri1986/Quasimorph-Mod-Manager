using Microsoft.Extensions.Logging;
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

public class ForNoUpdateFeed
{
    [Test]
    public async Task UsesGitHub_AndLogsNoWarning()
    {
        var logger = new FakeLogger<VelopackUpdateSourceFactory>();
        var factory = new VelopackUpdateSourceFactory(StartupOptions.Default, Substitute.For<IGitHubTokenStore>(), new UpdateChannelPolicy(), new SemanticVersionComparer(), new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()), logger);

        var source = factory.Create(QmmUpdateChannel.Stable);

        await Assert.That(source).IsTypeOf<ChannelGithubSource>();
        await Assert.That(logger.Collector.GetSnapshot().Any(entry => entry.Level >= LogLevel.Warning)).IsFalse();
    }
}