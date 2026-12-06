namespace QMM.Tests.Unit.Shell.WhenOpeningUrl;

public class ForOtherScheme : ShellLauncherTestBase
{
    [Test]
    [Arguments("file:///etc/passwd")]
    [Arguments("steam://run/2059170")]
    [Arguments("steam://url/CommunityFilePage/123/../../run/2059170")]
    [Arguments("steam://install/2059170")]
    [Arguments("javascript:alert(1)")]
    public async Task ThrowsArgument_WithoutRunningAnything(string address)
    {
        await Assert.That(() => Linux.OpenUrlAsync(new Uri(address), CancellationToken.None))
            .Throws<ArgumentException>();

        await Assert.That(Starter.Requests).IsEmpty();
    }

    [Test]
    public async Task ThrowsArgument_ForARelativeAddress()
    {
        await Assert.That(() => Linux.OpenUrlAsync(new Uri("docs/index.html", UriKind.Relative), CancellationToken.None))
            .Throws<ArgumentException>();
    }
}