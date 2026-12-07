using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;

namespace QMM.Tests.Unit.GitHub.WhenNamingRepository;

public class ShouldJoinOwnerAndRepository
{
    [Test]
    public async Task ForAnInstalledSource_AsRecorded()
    {
        var source = new GitHubModSource("SomeOwner", "Some-Repo", "*.zip", "v1", null, IncludePrerelease: false);

        await Assert.That(source.FullName).IsEqualTo("SomeOwner/Some-Repo");
        await Assert.That(source.Key).IsEqualTo("github:SomeOwner/Some-Repo");
    }

    [Test]
    public async Task ForATypedReference_AsTyped()
    {
        var reference = new GitHubRepositoryReference("SomeOwner", "Some-Repo", Tag: "v2");

        await Assert.That(reference.FullName).IsEqualTo("SomeOwner/Some-Repo");
    }
}