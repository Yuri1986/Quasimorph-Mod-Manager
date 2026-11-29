namespace QMM.Tests.Unit.SteamCmd.WhenBootstrappingSteamCmd;

public sealed class ForRestartAfterSelfUpdate : BootstrapTestBase
{
    [Test]
    public async Task ASecondQuitRunThatExitsWithZeroSucceeds()
    {
        ServeArchive(SteamCmdLikeArchive());
        EnqueueRun(7, "Update complete, launching Steamcmd...");
        EnqueueRun(0, "Loading Steam API...OK");

        var result = await BootstrapAsync();

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(Runner.Requests.Count).IsEqualTo(2);
        await Assert.That(Runner.Requests.All(r => r.Arguments.SequenceEqual(["+quit"]))).IsTrue();
    }
}