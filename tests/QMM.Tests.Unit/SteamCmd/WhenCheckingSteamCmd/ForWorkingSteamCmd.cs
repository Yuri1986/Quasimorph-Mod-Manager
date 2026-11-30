namespace QMM.Tests.Unit.SteamCmd.WhenCheckingSteamCmd;

public sealed class ForWorkingSteamCmd : CheckTestBase
{
    [Test]
    public async Task ACleanQuitRunSucceeds()
    {
        EnqueueRun(0, "Steam Console Client (c) Valve Corporation");

        var result = await CheckAsync();

        await Assert.That(result.IsSuccess).IsTrue();
        var run = Runner.Requests.Single();
        await Assert.That(run.FileName).IsEqualTo(FileSystem.Path.Combine(Folder, "steamcmd.sh"));
        await Assert.That(run.Arguments).IsEquivalentTo(["+quit"]);
    }

    [Test]
    public async Task ASelfUpdateExitIsFollowedByASecondRun()
    {
        EnqueueRun(7, "Update complete, launching...");
        EnqueueRun(0);

        var result = await CheckAsync();

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(Runner.Requests.Count).IsEqualTo(2);
    }
}