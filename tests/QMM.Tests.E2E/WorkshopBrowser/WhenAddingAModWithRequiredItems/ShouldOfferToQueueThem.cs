using System.Text.Json.Nodes;

using OpenQA.Selenium;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.WorkshopBrowser.WhenAddingAModWithRequiredItems;

/// <summary>
/// Issue 23 (F20, spec "Required items"): on a mod that requires other Workshop items (3842888790 requires three),
/// Add to queue in QMM's WebView2 window asks "Required items … Queue them too?", and "Queue them" adds the missing
/// ones next to it. Needs the network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldOfferToQueueThem
{
    private const string ModWithRequirements = "3842888790";
    private static readonly TimeSpan PageTimeout = TimeSpan.FromMinutes(1);

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Steam")]
    [Category("WebView2")]
    [Category("Windows")]
    [RunOn(OS.Windows)]
    public async Task AndQueuesThemOnYes()
    {
        using var game = new FakeGameInstall();
        game.WriteSettings(withSteamCmdStub: true);
        using var qmm = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), game.AppDataFolder);

        await qmm.ClickAsync("TopBar.Workshop");
        await qmm.TypeAsync("WorkshopBrowser.Address", "https://steamcommunity.com/sharedfiles/filedetails/?id=" + ModWithRequirements);
        qmm.PressKeys(Keys.Enter);
        var addToQueue = await qmm.FindAsync("WorkshopBrowser.AddToQueue");
        await qmm.WaitUntilAsync(() => addToQueue.Enabled, "the mod's page to load and enable Add to queue", PageTimeout);
        qmm.Click(addToQueue);

        await qmm.WaitUntilAsync(
            () => qmm.OpenDialogMessage()?.Contains("Queue them too?", StringComparison.Ordinal) == true,
            "the Required items question",
            PageTimeout);
        await Assert.That((await qmm.FindAsync("Dialog.Button1")).Text).IsEqualTo("Queue them");
        await qmm.ClickAsync("Dialog.Button1");

        await qmm.FindAsync($"Queue.Entry.{ModWithRequirements}", PageTimeout);
        await qmm.WaitUntilAsync(() => QueuedCount(game) >= 4, "the mod and its three required items to be queued", PageTimeout);
    }

    private static int QueuedCount(FakeGameInstall game)
    {
        var file = Path.Combine(game.AppDataFolder, "queue.json");
        if (!File.Exists(file))
        {
            return 0;
        }

        try
        {
            var root = JsonNode.Parse(File.ReadAllText(file))?.AsObject();
            var entries = root?.FirstOrDefault(property => property.Key.Equals("entries", StringComparison.OrdinalIgnoreCase)).Value;
            return entries is JsonArray array ? array.Count : 0;
        }
        catch (Exception exception) when (exception is IOException or System.Text.Json.JsonException)
        {
            return 0;
        }
    }
}