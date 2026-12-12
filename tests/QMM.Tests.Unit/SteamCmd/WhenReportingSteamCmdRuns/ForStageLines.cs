using QMM.Core.SteamCmd.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenReportingSteamCmdRuns;

/// <summary>
/// Within a run the text follows the stages SteamCMD's lines show, and only moves forward.
/// </summary>
public sealed class ForStageLines : SteamCmdRunReporterTestBase
{
    [Test]
    public async Task ARun_ShowsEachStageOnce_InOrder()
    {
        var reporter = CreateReporter(Item);

        reporter.StartRun();
        reporter.OnLine("[  0%] Checking for available updates...");
        reporter.OnLine("[ 40%] Downloading update...");
        reporter.OnLine("[ 40%] Downloading update...");
        reporter.OnLine("Connecting anonymously to Steam Public...OK");
        reporter.OnLine("Waiting for user info...OK");
        reporter.OnLine(SteamCmdOutputSamples.Success(Item));

        await Assert.That(Reports).IsEquivalentTo(
            [
                "Starting SteamCMD",
                "SteamCMD is updating itself: 0 %",
                "SteamCMD is updating itself: 40 %",
                "SteamCMD is connecting to Steam",
                $"SteamCMD is downloading Workshop item {Item}",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ALateLine_DoesNotTakeTheTextBack()
    {
        var reporter = CreateReporter(Item);

        reporter.StartRun();
        reporter.OnLine("Connecting anonymously to Steam Public...OK");
        reporter.OnLine("[  0%] Checking for available updates...");

        await Assert.That(Reports).IsEquivalentTo(
            ["Starting SteamCMD", "SteamCMD is connecting to Steam"],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ANewRun_StartsFromTheFirstStageAgain()
    {
        var reporter = CreateReporter(Item);
        reporter.StartRun();
        reporter.OnLine("Connecting anonymously to Steam Public...OK");

        reporter.StartRun();
        reporter.OnLine("[  0%] Checking for available updates...");

        await Assert.That(Reports.Last()).IsEqualTo("SteamCMD is updating itself: 0 %");
    }

    [Test]
    public async Task SeveralItems_AreNumberedByTheirPlaceAmongAllItemsAskedFor()
    {
        var reporter = CreateReporter(Item, Other);

        reporter.StartRun();
        reporter.OnLine(SteamCmdOutputSamples.Success(Other));

        await Assert.That(Reports.Last()).IsEqualTo($"SteamCMD is downloading Workshop item {Other} (2 of 2)");
    }

    [Test]
    public async Task WithoutProgress_NothingIsReportedAndNothingFails()
    {
        var reporter = new SteamCmdRunReporter(null, new SteamCmdOutputParser(), [Item]);

        reporter.StartRun();
        reporter.OnLine("Connecting anonymously to Steam Public...OK");
        reporter.ReportBusyPause(15, 1, 2);

        await Assert.That(Reports).IsEmpty();
    }
}