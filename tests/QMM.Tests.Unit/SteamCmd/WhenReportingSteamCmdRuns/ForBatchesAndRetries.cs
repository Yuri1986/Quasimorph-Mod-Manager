namespace QMM.Tests.Unit.SteamCmd.WhenReportingSteamCmdRuns;

/// <summary>
/// A batch names its items in every later text; a retry run says so in place of "Starting SteamCMD".
/// </summary>
public sealed class ForBatchesAndRetries : SteamCmdRunReporterTestBase
{
    [Test]
    public async Task ABatch_IsReported_AndNamedInItsStages()
    {
        var reporter = CreateReporter(1, 2, 3, 4, 5);

        reporter.StartBatch(4, 5);
        reporter.StartRun();
        reporter.OnLine("Connecting anonymously to Steam Public...OK");
        reporter.OnLine(SteamCmdOutputSamples.Success(4));

        await Assert.That(Reports).IsEquivalentTo(
            [
                "Downloading Workshop items 4–5 of 5 with SteamCMD",
                "Starting SteamCMD (Workshop items 4–5 of 5)",
                "SteamCMD is connecting to Steam (Workshop items 4–5 of 5)",
                "SteamCMD is downloading Workshop item 4 (4 of 5)",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task TheOneRetry_SaysHowManyItems()
    {
        var reporter = CreateReporter(Item, Other);

        reporter.StartRetryRun(2);

        await Assert.That(Reports).IsEquivalentTo(["Downloading 2 Workshop item(s) again with SteamCMD"]);
    }

    [Test]
    public async Task ABusyRetry_ShowsThePauseAndTheAttempt()
    {
        var reporter = CreateReporter(Item, Other);

        reporter.ReportBusyPause(15, 1, 2);
        reporter.StartBusyRetryRun(2, 1, 2);

        await Assert.That(Reports).IsEquivalentTo(
            [
                "Steam is busy; trying again in 15 s (attempt 1 of 2)",
                "Downloading 2 Workshop item(s) again with SteamCMD (attempt 1 of 2)",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ARetryRun_ShowsItsOwnStagesFromTheStart()
    {
        var reporter = CreateReporter(Item);
        reporter.StartRun();
        reporter.OnLine(SteamCmdOutputSamples.Success(Item));

        reporter.StartRetryRun(1);
        reporter.OnLine("Connecting anonymously to Steam Public...OK");

        await Assert.That(Reports.Last()).IsEqualTo("SteamCMD is connecting to Steam");
    }
}