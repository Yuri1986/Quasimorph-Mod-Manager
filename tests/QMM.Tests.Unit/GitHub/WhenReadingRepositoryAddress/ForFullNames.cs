using QMM.Core.GitHub.Services;
using QMM.Core.Queue.Models;

namespace QMM.Tests.Unit.GitHub.WhenReadingRepositoryAddress;

/// <summary>
/// A repository written as <c>owner/repo</c> (a mod list's entry), read with the same owner and name rules as a typed
/// address.
/// </summary>
public class ForFullNames
{
    private readonly GitHubUrls _urls = new();

    [Test]
    [Arguments("owner/repo", "owner", "repo")]
    [Arguments("o-1/re.po_name-2", "o-1", "re.po_name-2")]
    [Arguments("owner/repo.git", "owner", "repo.git")]
    public async Task AValidFullName_GivesItsOwnerAndRepository(string fullName, string owner, string repository)
    {
        var found = _urls.TryParseFullName(fullName, out var reference);

        await Assert.That(found).IsTrue();
        await Assert.That(reference).IsEqualTo(new GitHubRepositoryReference(owner, repository, null));
    }

    [Test]
    [Arguments("")]
    [Arguments("owner")]
    [Arguments("owner/")]
    [Arguments("/repo")]
    [Arguments("-owner/repo")]
    [Arguments("owner/.")]
    [Arguments("owner/..")]
    [Arguments("owner/repo/releases")]
    [Arguments(" owner/repo")]
    [Arguments("own%2Der/repo")]
    [Arguments("https://github.com/owner/repo")]
    [Arguments("owner/repo\n")]
    [Arguments("owner\n/repo")]
    public async Task AnythingElse_IsRefused(string fullName)
    {
        await Assert.That(_urls.TryParseFullName(fullName, out var reference)).IsFalse();
        await Assert.That(reference).IsNull();
    }
}