using Microsoft.Extensions.DependencyInjection;

using QMM.App.GitHub.Services;
using QMM.App.GitHub.ViewModels;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Services;
using QMM.Core.Secrets.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Platform.Linux.Secrets.Services;
using QMM.Platform.Windows.Secrets.Services;

namespace QMM.Tests.Unit.Composition.WhenBuildingContainer;

public class ShouldResolveGitHub : ContainerTestBase
{
    [Test]
    public async Task TheClientRunnerAndDialogs_WithOneSharedClientAndCache()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IGitHubReleaseClient>())
            .IsSameReferenceAs(services.GetRequiredService<IGitHubReleaseClient>());
        await Assert.That(services.GetRequiredService<IGitHubResponseCache>())
            .IsSameReferenceAs(services.GetRequiredService<IGitHubResponseCache>());
        await Assert.That(services.GetRequiredService<IGitHubQueueRunner>()).IsTypeOf<GitHubQueueRunner>();
        await Assert.That(services.GetRequiredService<IGitHubQueueCandidateResolver>()).IsNotNull();
        await Assert.That(services.GetRequiredService<IGitHubChoices>()).IsTypeOf<DialogGitHubChoices>();
        await Assert.That(services.GetRequiredService<GitHubTokenViewModel>()).IsNotNull();
    }

    [Test]
    public async Task TheRealTokenStatus_ReplacesThePlaceholder()
    {
        using var services = Build();

        await Assert.That(services.GetRequiredService<IGitHubTokenStatus>()).IsTypeOf<GitHubTokenStore>();
        await Assert.That(services.GetServices<IGitHubTokenStatus>().Count()).IsEqualTo(1);
    }

    [Test]
    public async Task TheOsSecretStore()
    {
        using var services = Build();

        var expected = OperatingSystem.IsWindows() ? typeof(WindowsSecretStore) : typeof(LinuxSecretStore);
        await Assert.That(services.GetRequiredService<ISecretStore>().GetType()).IsEqualTo(expected);
    }
}