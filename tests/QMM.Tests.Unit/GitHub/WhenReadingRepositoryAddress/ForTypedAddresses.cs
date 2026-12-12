using QMM.Core.GitHub.Services;
using QMM.Core.Queue.Models;

namespace QMM.Tests.Unit.GitHub.WhenReadingRepositoryAddress;

/// <summary>
/// The GitHub host, and the repository, releases and release addresses a user types.
/// </summary>
public class ForTypedAddresses
{
    private readonly GitHubUrls _urls = new();

    [Test]
    [Arguments("https://github.com/o/r", true)]
    [Arguments("http://WWW.GitHub.com/o/r", true)]
    [Arguments("https://gist.github.com/o/r", false)]
    [Arguments("https://github.com.example.org/o/r", false)]
    public async Task TheHost_IsGitHubWithOrWithoutWww(string address, bool expected)
    {
        await Assert.That(_urls.IsGitHubHost(new Uri(address))).IsEqualTo(expected);
    }

    [Test]
    public async Task ARelativeAddress_IsNotOnGitHub()
    {
        await Assert.That(_urls.IsGitHubHost(new Uri("o/r", UriKind.Relative))).IsFalse();
    }

    [Test]
    [Arguments("https://github.com/owner/repo", "owner", "repo", null)]
    [Arguments("https://github.com/owner/repo.git", "owner", "repo", null)]
    [Arguments("https://github.com/owner/repo/releases", "owner", "repo", null)]
    [Arguments("https://github.com/owner/repo/RELEASES/TAG/v1.0", "owner", "repo", "v1.0")]
    [Arguments("https://github.com/owner/repo/releases/tag/release/1.2", "owner", "repo", "release/1.2")]
    [Arguments("https://github.com/owner/re%2Dpo", "owner", "re-po", null)]
    public async Task ARepositoryAddress_GivesItsOwnerRepositoryAndTag(string address, string owner, string repository, string? tag)
    {
        var found = _urls.TryGetRepository(new Uri(address), out var reference);

        await Assert.That(found).IsTrue();
        await Assert.That(reference).IsEqualTo(new GitHubRepositoryReference(owner, repository, tag));
    }

    [Test]
    [Arguments("https://github.com/owner")]
    [Arguments("https://github.com/-owner/repo")]
    [Arguments("https://github.com/owner/my%20repo")]
    [Arguments("https://github.com/owner/repo/issues")]
    [Arguments("https://github.com/owner/repo/releases/latest")]
    [Arguments("https://github.com/owner/repo/releases/tag")]
    [Arguments("https://github.com/owner/repo%0A")]
    [Arguments("https://github.com/owner%0A/repo")]
    public async Task OtherAddresses_NameNoRepository(string address)
    {
        await Assert.That(_urls.TryGetRepository(new Uri(address), out var reference)).IsFalse();
        await Assert.That(reference).IsNull();
    }
}