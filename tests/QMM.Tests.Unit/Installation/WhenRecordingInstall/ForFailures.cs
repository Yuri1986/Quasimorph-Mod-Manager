using Microsoft.Extensions.Logging;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Models;

namespace QMM.Tests.Unit.Installation.WhenRecordingInstall;

/// <summary>
/// The bookkeeping after the new folder is in place: every step runs even when an earlier one fails, each failure is
/// logged once as an error and becomes a warning, and nothing is cancelled.
/// </summary>
public class ForFailures : InstallBookkeeperTestBase
{
    [Test]
    public async Task AFailedStateWrite_AndAFailedTrash_BecomeWarnings_AndTheLoadOrderIsStillUpdated()
    {
        StateStore.SetAsync(Entry, Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("disk full"));
        Trash.MoveToTrashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("in use"));

        var result = await Bookkeeper.RecordAsync(ModsFolder, Entry, TargetFolderReason.New, ["Old"]);

        await Assert.That(result.Recorded).IsFalse();
        await Assert.That(result.ReplacedFolders).IsEmpty();
        await Assert.That(result.AddedToLoadOrder).IsTrue();
        await Assert.That(result.Warnings).IsEquivalentTo(
            [
                "Nice Mod is installed, but QMM couldn't record it: disk full",
                "Couldn't send the replaced folder Old to the trash: in use",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        var errors = Log.Collector.GetSnapshot().Where(record => record.Level >= LogLevel.Warning).ToList();
        await Assert.That(errors).Count().IsEqualTo(2);
        await Assert.That(errors.All(record => record.Level == LogLevel.Error && record.Exception is not null)).IsTrue();
    }

    [Test]
    public async Task NoGameDataFolder_IsAWarning_LoggedOnce()
    {
        ModPrefs.UpdateAsync(Arg.Any<Func<ModLoadOrder, ModLoadOrder>>(), Arg.Any<CancellationToken>()).Returns(ModPrefsUpdate.NotConfigured);

        var result = await Bookkeeper.RecordAsync(ModsFolder, Entry, TargetFolderReason.New, []);

        await Assert.That(result.AddedToLoadOrder).IsFalse();
        await Assert.That(result.Warnings).IsEquivalentTo(
            ["Nice Mod isn't in the game's load order because the Game data folder isn't set. Set it in Settings."]);
        await Assert.That(Log.Collector.GetSnapshot().Count(record => record.Level == LogLevel.Warning)).IsEqualTo(1);
    }
}