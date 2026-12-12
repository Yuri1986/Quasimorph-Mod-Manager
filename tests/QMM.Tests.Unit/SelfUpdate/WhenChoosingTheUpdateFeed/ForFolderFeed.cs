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

public class ForFolderFeed
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "qmm-update-feed");

    [Test]
    public async Task UsesTheFolder_AndLogsAWarningOnce()
    {
        var logger = new FakeLogger<VelopackUpdateSourceFactory>();
        var factory = new VelopackUpdateSourceFactory(StartupOptions.Default with { UpdateFeed = _folder }, Substitute.For<IGitHubTokenStore>(), new UpdateChannelPolicy(), new SemanticVersionComparer(), new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()), logger);

        var first = factory.Create(QmmUpdateChannel.Stable);
        var second = factory.Create(QmmUpdateChannel.ReleaseCandidate);

        await Assert.That(first).IsTypeOf<SimpleFileSource>();
        await Assert.That(second).IsTypeOf<SimpleFileSource>();
        var warnings = logger.Collector.GetSnapshot().Where(entry => entry.Level == LogLevel.Warning).ToList();
        await Assert.That(warnings.Count).IsEqualTo(1);
        await Assert.That(warnings[0].Message).Contains(Path.GetFullPath(_folder));
    }

    [Test]
    public async Task NeverReadsTheGitHubToken()
    {
        var token = Substitute.For<IGitHubTokenStore>();
        var factory = new VelopackUpdateSourceFactory(StartupOptions.Default with { UpdateFeed = _folder }, token, new UpdateChannelPolicy(), new SemanticVersionComparer(), new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()), new FakeLogger<VelopackUpdateSourceFactory>());

        _ = factory.Create(QmmUpdateChannel.Stable);

        await Assert.That(token.ReceivedCalls().Any()).IsFalse();
    }
}