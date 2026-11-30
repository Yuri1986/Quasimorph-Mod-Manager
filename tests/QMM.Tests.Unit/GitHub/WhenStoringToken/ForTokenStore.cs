using NSubstitute;

using QMM.Core.GitHub.Services;
using QMM.Core.Secrets.Abstractions;
using QMM.Core.Secrets.Models;

namespace QMM.Tests.Unit.GitHub.WhenStoringToken;

public class ForTokenStore
{
    private readonly ISecretStore _secrets = Substitute.For<ISecretStore>();
    private readonly GitHubTokenStore _store;

    public ForTokenStore()
    {
        _store = new GitHubTokenStore(_secrets);
    }

    [Test]
    public async Task ATokenIsStoredTrimmed_UnderItsSecretName()
    {
        _store.Set("  abc  ");

        _secrets.Received(1).Set(SecretNames.GitHubToken, "abc");
        await Assert.That(SecretNames.GitHubToken).IsEqualTo("github-token");
    }

    [Test]
    public async Task AnEmptyToken_ClearsIt()
    {
        _store.Set("   ");

        _secrets.Received(1).Delete(SecretNames.GitHubToken);
        _secrets.DidNotReceiveWithAnyArgs().Set(default!, default!);
        await Task.CompletedTask;
    }

    [Test]
    public async Task IsSet_FollowsTheStoredValue()
    {
        _secrets.Get(SecretNames.GitHubToken).Returns((string?)null, "  ", "abc");

        await Assert.That(_store.IsSet).IsFalse();
        await Assert.That(_store.IsSet).IsFalse();
        await Assert.That(_store.IsSet).IsTrue();
    }
}