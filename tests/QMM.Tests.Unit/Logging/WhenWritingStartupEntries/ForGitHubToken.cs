using NSubstitute;

namespace QMM.Tests.Unit.Logging.WhenWritingStartupEntries;

public class ForGitHubToken : StartupLogTestBase
{
    [Test]
    public async Task StoredToken_IsShownAsSet()
    {
        GitHubToken.IsSet.Returns(true);

        await Assert.That(Write()).Contains("Setting GitHubToken = set");
    }

    [Test]
    public async Task MissingToken_IsShownAsNotSet()
    {
        GitHubToken.IsSet.Returns(false);

        await Assert.That(Write()).Contains("Setting GitHubToken = not set");
    }
}