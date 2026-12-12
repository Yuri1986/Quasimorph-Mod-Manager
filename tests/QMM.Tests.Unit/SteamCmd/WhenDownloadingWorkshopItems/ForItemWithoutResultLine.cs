using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.Core.SteamCmd.Models;
using QMM.Core.SteamCmd.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenDownloadingWorkshopItems;

/// <summary>
/// Issue #38: an item SteamCMD printed nothing for counts as downloaded when its download folder was written during
/// the run.
/// </summary>
public sealed class ForItemWithoutResultLine : SteamCmdTestBase
{
    private const ulong Silent = SteamCmdOutputSamples.Silent;

    private string ItemFolder(ulong id) =>
        FileSystem.Path.Combine(Folder, "steamapps", "workshop", "content", "2059170", id.ToString(CultureInfo.InvariantCulture));

    private void WriteItem(ulong id, DateTimeOffset writtenAt)
    {
        var folder = FileSystem.Path.Combine(ItemFolder(id), "Assets");
        FileSystem.Directory.CreateDirectory(folder);
        var file = FileSystem.Path.Combine(folder, "mod.dll");
        FileSystem.File.WriteAllText(file, "x");
        FileSystem.File.SetLastWriteTimeUtc(file, writtenAt.UtcDateTime);
    }

    [Test]
    public async Task AFolderWrittenDuringTheRun_IsAccepted_WithAWarning_AndNotRetried()
    {
        WriteItem(Silent, FakeClock.DefaultStart.AddSeconds(30));
        EnqueueRun(0, "Steam Console Client (c) Valve Corporation");

        var result = await CreateClient().DownloadAsync([Silent], null, CancellationToken.None);

        await Assert.That(result.Items.Single().IsSuccess).IsTrue();
        await Assert.That(((SteamCmdItemDownloaded)result.Items.Single()).Path).IsEqualTo(ItemFolder(Silent));
        await Assert.That(Runner.Requests.Count).IsEqualTo(1);
        await Assert.That(ClientLogger.Collector.GetSnapshot().Any(record =>
            record.Level == LogLevel.Warning && record.Message.Contains("printed no result", StringComparison.Ordinal))).IsTrue();
    }

    [Test]
    public async Task AFolderJustWithinTheTimeTolerance_IsAccepted()
    {
        WriteItem(Silent, FakeClock.DefaultStart.AddSeconds(-1));
        EnqueueRun(0);

        var result = await CreateClient().DownloadAsync([Silent], null, CancellationToken.None);

        await Assert.That(result.Items.Single().IsSuccess).IsTrue();
    }

    [Test]
    public async Task AFolderFromAnEarlierRun_DoesNotCount()
    {
        WriteItem(Silent, FakeClock.DefaultStart.AddHours(-1));
        EnqueueRun(0);
        EnqueueRun(0);

        var result = await CreateClient().DownloadAsync([Silent], null, CancellationToken.None);

        await Assert.That(result.Items.Single().IsSuccess).IsFalse();
        await Assert.That(((SteamCmdItemFailed)result.Items.Single()).Error).IsEqualTo(SteamCmdClient.NoResultReason);
        await Assert.That(Runner.Requests.Count).IsEqualTo(2);
    }

    [Test]
    public async Task AnEmptyFolder_DoesNotCount()
    {
        FileSystem.Directory.CreateDirectory(ItemFolder(Silent));
        EnqueueRun(0);
        EnqueueRun(0);

        var result = await CreateClient().DownloadAsync([Silent], null, CancellationToken.None);

        await Assert.That(result.Items.Single().IsSuccess).IsFalse();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AFolderThatCannotBeListed_DoesNotCount_AndFailsOnlyThatItem(bool accessDenied)
    {
        WriteItem(Silent, FakeClock.DefaultStart.AddSeconds(30));
        FileSystem.EnumerateFilesFault = _ => accessDenied ? new UnauthorizedAccessException("denied") : new IOException("gone");
        EnqueueRun(0);
        EnqueueRun(0);

        var result = await CreateClient().DownloadAsync([Silent], null, CancellationToken.None);

        await Assert.That(result.Problem).IsNull();
        await Assert.That(((SteamCmdItemFailed)result.Items.Single()).Error).IsEqualTo(SteamCmdClient.NoResultReason);
    }

    [Test]
    public async Task AnExplicitFailureLine_WinsOverAFreshFolder()
    {
        WriteItem(SteamCmdOutputSamples.Failed, FakeClock.DefaultStart.AddSeconds(30));
        EnqueueRun(0, SteamCmdOutputSamples.MixedBatch);
        EnqueueRun(0, SteamCmdOutputSamples.MixedBatch);

        var result = await CreateClient().DownloadAsync([SteamCmdOutputSamples.Failed], null, CancellationToken.None);

        await Assert.That(result.Items.Single().IsSuccess).IsFalse();
        await Assert.That(((SteamCmdItemFailed)result.Items.Single()).Error).IsEqualTo("SteamCMD: download failed (File Not Found)");
    }
}