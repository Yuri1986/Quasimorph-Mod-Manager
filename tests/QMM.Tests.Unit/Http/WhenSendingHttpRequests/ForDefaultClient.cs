using Avalonia.Controls.ApplicationLifetimes;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using QMM.App.DependencyInjection;
using QMM.App.Startup.Models;
using QMM.Core.DependencyInjection;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Models;
using QMM.Core.Http.Services;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Tests.Unit.Http.WhenSendingHttpRequests;

public class ForDefaultClient
{
    [Test]
    public async Task UserAgent_NamesQmmItsVersionAndTheRepository()
    {
        var version = Substitute.For<IVersionProvider>();
        version.InformationalVersion.Returns("1.2.3");

        var userAgent = new UserAgent(version, new GitHubUrls());

        await Assert.That(string.Join(' ', userAgent.Values.Select(v => v.ToString())))
            .IsEqualTo("QMM/1.2.3 (+https://github.com/Yuri1986/Quasimorph-Mod-Manager)");
    }

    [Test]
    public async Task UserAgent_ResolvesFromTheCoreRegistrationsAlone()
    {
        var services = new ServiceCollection();
        services.AddQmmCore();
        using var provider = services.BuildServiceProvider();

        var userAgent = provider.GetRequiredService<IUserAgent>();

        await Assert.That(userAgent.Values[^1].ToString()).IsEqualTo("(+https://github.com/Yuri1986/Quasimorph-Mod-Manager)");
    }

    [Test]
    public async Task RegisteredClient_SendsQmmsUserAgent()
    {
        using var services = CompositionRoot.Build(
            StartupOptions.Default,
            Substitute.For<IClassicDesktopStyleApplicationLifetime>());

        using var client = services.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientNames.Default);

        await Assert.That(client.DefaultRequestHeaders.UserAgent.ToString()).StartsWith("QMM/");
    }
}