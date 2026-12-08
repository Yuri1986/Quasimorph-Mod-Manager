using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.Installation.Models;
using QMM.Core.Installation.Services;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.Trash.Abstractions;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Installation.WhenRecordingInstall;

/// <summary>
/// The bookkeeping after the new folder is in place: every step runs even when an earlier one fails, each failure is
/// logged once as an error and becomes a warning, and nothing is cancelled.
/// </summary>
public class ForFailures
{
    private static readonly ModStateEntry Entry =
        new("Folder", "Nice Mod", "NiceMod", new ManualModSource(), null, FakeClock.DefaultStart);

    private readonly FakeFileSystem _fileSystem = new();
    private readonly IModStateStore _stateStore = Substitute.For<IModStateStore>();
    private readonly ITrash _trash = Substitute.For<ITrash>();
    private readonly IModPrefsStore _modPrefs = Substitute.For<IModPrefsStore>();
    private readonly FakeLogger<InstallBookkeeper> _log = new();
    private readonly InstallBookkeeper _bookkeeper;
    private readonly string _modsFolder;

    public ForFailures()
    {
        _modsFolder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "mods");
        _modPrefs.UpdateAsync(Arg.Any<Func<ModLoadOrder, ModLoadOrder>>(), Arg.Any<CancellationToken>()).Returns(true);
        _bookkeeper = new InstallBookkeeper(_fileSystem, _stateStore, _trash, _modPrefs, _log);
    }

    [Test]
    public async Task WithoutFailures_EachStepRuns_WithoutCancellation()
    {
        var result = await _bookkeeper.RecordAsync(_modsFolder, Entry, TargetFolderReason.New, ["Old"]);

        await Assert.That(result.Recorded).IsTrue();
        await Assert.That(result.ReplacedFolders).IsEquivalentTo(["Old"]);
        await Assert.That(result.AddedToLoadOrder).IsTrue();
        await Assert.That(result.Warnings).IsEmpty();
        await _stateStore.Received(1).SetAsync(Entry, CancellationToken.None);
        await _trash.Received(1).MoveToTrashAsync(_fileSystem.Path.Combine(_modsFolder, "Old"), CancellationToken.None);
        await _stateStore.Received(1).RemoveAsync("Old", CancellationToken.None);
    }

    [Test]
    public async Task TheModAlreadyInTheLoadOrder_IsNotAddedAgain()
    {
        Func<ModLoadOrder, ModLoadOrder>? change = null;
        _modPrefs.UpdateAsync(Arg.Do<Func<ModLoadOrder, ModLoadOrder>>(given => change = given), Arg.Any<CancellationToken>())
            .Returns(true);

        await _bookkeeper.RecordAsync(_modsFolder, Entry, TargetFolderReason.New, []);

        await Assert.That(change!(new ModLoadOrder(["NiceMod"], [])).Order).IsEquivalentTo(["NiceMod"]);
        await Assert.That(change!(new ModLoadOrder(["Other"], [])).Order)
            .IsEquivalentTo(["Other", "NiceMod"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(TargetFolderReason.New, true)]
    [Arguments(TargetFolderReason.Tracked, false)]
    [Arguments(TargetFolderReason.AdoptedByFolderName, false)]
    [Arguments(TargetFolderReason.AdoptedByUniqueModName, false)]
    public async Task ANameNewToTheLoadOrder_IsInactive_OnlyInANewFolder(TargetFolderReason reason, bool disabled)
    {
        Func<ModLoadOrder, ModLoadOrder>? change = null;
        _modPrefs.UpdateAsync(Arg.Do<Func<ModLoadOrder, ModLoadOrder>>(given => change = given), Arg.Any<CancellationToken>())
            .Returns(true);

        await _bookkeeper.RecordAsync(_modsFolder, Entry, reason, []);

        await Assert.That(change!(new ModLoadOrder(["Other"], [])).Disabled.Contains("NiceMod")).IsEqualTo(disabled);
    }

    [Test]
    public async Task AFailedStateWrite_AndAFailedTrash_BecomeWarnings_AndTheLoadOrderIsStillUpdated()
    {
        _stateStore.SetAsync(Entry, Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("disk full"));
        _trash.MoveToTrashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("in use"));

        var result = await _bookkeeper.RecordAsync(_modsFolder, Entry, TargetFolderReason.New, ["Old"]);

        await Assert.That(result.Recorded).IsFalse();
        await Assert.That(result.ReplacedFolders).IsEmpty();
        await Assert.That(result.AddedToLoadOrder).IsTrue();
        await Assert.That(result.Warnings).IsEquivalentTo(
            [
                "Nice Mod is installed, but QMM couldn't record it: disk full",
                "Couldn't send the replaced folder Old to the trash: in use",
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        var errors = _log.Collector.GetSnapshot().Where(record => record.Level >= LogLevel.Warning).ToList();
        await Assert.That(errors).Count().IsEqualTo(2);
        await Assert.That(errors.All(record => record.Level == LogLevel.Error && record.Exception is not null)).IsTrue();
    }

    [Test]
    public async Task NoGameDataFolder_IsAWarning_LoggedOnce()
    {
        _modPrefs.UpdateAsync(Arg.Any<Func<ModLoadOrder, ModLoadOrder>>(), Arg.Any<CancellationToken>()).Returns(false);

        var result = await _bookkeeper.RecordAsync(_modsFolder, Entry, TargetFolderReason.New, []);

        await Assert.That(result.AddedToLoadOrder).IsFalse();
        await Assert.That(result.Warnings).IsEquivalentTo(
            ["Nice Mod isn't in the game's load order because the Game data folder isn't set. Set it in Settings."]);
        await Assert.That(_log.Collector.GetSnapshot().Count(record => record.Level == LogLevel.Warning)).IsEqualTo(1);
    }
}