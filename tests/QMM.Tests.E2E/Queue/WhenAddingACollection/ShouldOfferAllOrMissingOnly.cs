using System.Globalization;
using System.Text.RegularExpressions;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Queue.WhenAddingACollection;

/// <summary>
/// Scenario S06 (spec "Download queue": collections, acceptance test 14): adding a real Quasimorph Workshop collection
/// asks "Add missing only" / "Add all" / "Cancel" with its item count. Cancel queues nothing; Add all queues its items.
/// Needs the network (the Steam Web API); nothing is downloaded.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public partial class ShouldOfferAllOrMissingOnly
{
    // A public Quasimorph collection ("Vanilla QoL Mods", 10 of NBKRedSpy's mods), picked 2026-12-05.
    private const string CollectionId = "3466778759";
    private const string CollectionPage = "https://steamcommunity.com/sharedfiles/filedetails/?id=" + CollectionId;
    private static readonly TimeSpan SteamTimeout = TimeSpan.FromMinutes(2);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    public async Task AndQueueItsItems()
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(0);

        await screens.AddToQueueAsync(CollectionPage);
        var question = await screens.WaitForDialogAsync("is a collection of", SteamTimeout);
        await Assert.That(question).Contains(CollectionId).And.Contains("None of them is installed yet.");
        await screens.AnswerDialogAsync("Cancel");
        await qmm.WaitUntilAsync(
            () => Task.FromResult(new QmmLogReader(game.AppDataFolder).Tail().Contains($"Collection {CollectionId}:", StringComparison.Ordinal)),
            "QMM to log that the collection was cancelled");
        await Assert.That(!await qmm.ExistsAsync("Queue.Summary") || (await qmm.ReadTextAsync("Queue.Summary")).StartsWith("0 items", StringComparison.Ordinal))
            .IsTrue().Because("Cancel queues nothing from the collection");

        await screens.AddToQueueAsync(CollectionId);
        question = await screens.WaitForDialogAsync("is a collection of", SteamTimeout);
        var size = int.Parse(ItemCount().Match(question).Groups[1].Value, CultureInfo.InvariantCulture);
        await Assert.That(size).IsGreaterThan(0);
        await screens.AnswerDialogAsync("Add all");
        var summary = string.Empty;
        await qmm.WaitUntilAsync(
            async () => !(summary = await qmm.ReadTextAsync("Queue.Summary")).StartsWith("0 items", StringComparison.Ordinal),
            "Add all to queue the collection's items",
            SteamTimeout);

        // Items Steam no longer serves are left out (and listed in a dialog), so the queue may hold fewer.
        var queued = int.Parse(summary.Split(' ')[0], CultureInfo.InvariantCulture);
        await Assert.That(queued).IsGreaterThan(0).And.IsLessThanOrEqualTo(size);
    }

    [GeneratedRegex(@"is a collection of (\d+) item")]
    private static partial Regex ItemCount();
}