using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;

namespace QMM.Tests.Unit.Queue.WhenClassifyingInput;

public class ForGitHubInput
{
    private readonly ModInputClassifier _classifier = new();

    [Test]
    [Arguments("https://github.com/owner-1/My.Repo_x", null)]
    [Arguments("https://github.com/owner-1/My.Repo_x/", null)]
    [Arguments("https://github.com/owner-1/My.Repo_x.git", null)]
    [Arguments("github.com/owner-1/My.Repo_x/releases", null)]
    [Arguments("https://www.github.com/owner-1/My.Repo_x/releases/tag/v1.2.0", "v1.2.0")]
    [Arguments("https://github.com/owner-1/My.Repo_x/releases/tag/release/1.2", "release/1.2")]
    public async Task ARepositoryUrl_IsClassifiedAsGitHub(string text, string? tag)
    {
        var result = _classifier.Classify(text).Single();

        await Assert.That(result.Kind).IsEqualTo(ModInputKind.GitHub);
        await Assert.That(result.GitHub).IsEqualTo(new GitHubRepositoryReference("owner-1", "My.Repo_x", tag));
    }

    [Test]
    public async Task AGitHubUrl_SaysItCantBeQueuedYet()
    {
        var result = _classifier.Classify("https://github.com/owner/repo").Single();

        await Assert.That(result.Reason).IsEqualTo(ModInputClassifier.GitHubNotYetReason);
    }

    [Test]
    [Arguments("https://github.com/owner")]
    [Arguments("https://github.com/owner/repo/issues")]
    [Arguments("https://github.com/owner/repo/releases/latest")]
    [Arguments("https://github.com/owner/repo/releases/tag")]
    [Arguments("https://github.com/-bad/repo")]
    [Arguments("https://github.com/owner/..")]
    public async Task AnotherGitHubPage_IsRejected(string text)
    {
        var result = _classifier.Classify(text).Single();

        await Assert.That(result.Kind).IsEqualTo(ModInputKind.Rejected);
        await Assert.That(result.Reason).IsEqualTo(ModInputClassifier.NotGitHubRepositoryReason);
    }
}