using System.Text;

namespace QMM.Tests.Unit.SteamCmd.WhenDownloadingWorkshopItems;

/// <summary>
/// The progress text follows the stages SteamCMD's lines show. SteamCMD buffers its output, so lines can arrive late
/// and out of order (a log from 2026-12-09 had the self-update's lines after the download's result).
/// </summary>
public sealed class ForStageLines : SteamCmdTestBase
{
    private const ulong Item = 3836086814;
    private const ulong Other = 1000000002;

    private static string Success(ulong id) =>
        $"Downloading item {id} ...Success. Downloaded item {id} to \"{{folder}}/steamapps/workshop/content/2059170/{id}\" (108569 bytes) Unloading Steam API...OK";

    private async Task<List<string>> ReportsOf(params ulong[] ids)
    {
        var reports = new List<string>();
        _ = await CreateClient().DownloadAsync(ids, new SynchronousProgress(reports.Add), CancellationToken.None);
        return reports;
    }

    [Test]
    public async Task ARun_ShowsEachStageOnce_InOrder()
    {
        EnqueueRun(
            0,
            "[  0%] Checking for available updates...",
            "[ 40%] Downloading update...",
            "Steam Console Client (c) Valve Corporation - version 1794537082",
            "Loading Steam API...OK",
            "Connecting anonymously to Steam Public...Retrying... ",
            "OK",
            "Waiting for client config...OK",
            "Waiting for user info...OK",
            Success(Item));

        var reports = await ReportsOf(Item);

        await Assert.That(reports).IsEquivalentTo(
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
    public async Task ALateSelfUpdateLine_DoesNotTakeTheTextBack()
    {
        EnqueueRun(
            0,
            "Connecting anonymously to Steam Public...OK",
            Success(Item),
            "[  0%] Wyszukiwanie dostępnych aktualizacji…",
            "[----] Weryfikowanie instalacji…");

        var reports = await ReportsOf(Item);

        await Assert.That(reports.Last()).IsEqualTo($"SteamCMD is downloading Workshop item {Item}");
        await Assert.That(reports.Any(report => report.Contains("updating", StringComparison.Ordinal))).IsFalse();
    }

    [Test]
    public async Task SeveralItems_AreNumbered()
    {
        EnqueueRun(0, Success(Item), Success(Other));

        var reports = await ReportsOf(Item, Other);

        await Assert.That(reports).Contains($"SteamCMD is downloading Workshop item {Item} (1 of 2)");
        await Assert.That(reports).Contains($"SteamCMD is downloading Workshop item {Other} (2 of 2)");
    }

    [Test]
    public async Task TheRetryRun_SaysSo_ThenShowsItsOwnStages()
    {
        EnqueueRun(0, $"Downloading item {Item} ...ERROR! Download item {Item} failed (Failure).");
        EnqueueRun(0, "Connecting anonymously to Steam Public...OK", Success(Item));

        var reports = await ReportsOf(Item);

        await Assert.That(reports).IsEquivalentTo(
            [
                "Starting SteamCMD",
                $"SteamCMD is downloading Workshop item {Item}",
                "Downloading 1 Workshop item(s) again with SteamCMD",
                "SteamCMD is connecting to Steam",
                $"SteamCMD is downloading Workshop item {Item}",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task SteamCmdsOutput_IsDecodedAsUtf8()
    {
        EnqueueRun(0, Success(Item));

        _ = await ReportsOf(Item);

        await Assert.That(Runner.Requests.Single().OutputEncoding).IsEqualTo(Encoding.UTF8);
    }

    private sealed class SynchronousProgress : IProgress<string>
    {
        private readonly Action<string> _report;

        public SynchronousProgress(Action<string> report) => _report = report;

        public void Report(string value) => _report(value);
    }
}