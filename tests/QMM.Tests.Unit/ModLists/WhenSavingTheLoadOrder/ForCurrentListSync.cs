using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.Library.Abstractions;
using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.Services;
using QMM.Core.Library.Models;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.ModLists.WhenSavingTheLoadOrder;

/// <summary>
/// Spec "Mod lists": after Apply to game the stored current list follows what was written, except while a list just
/// loaded or just saved as a new list is the one being written.
/// </summary>
public class ForCurrentListSync
{
    private readonly IModListSession _session = Substitute.For<IModListSession>();
    private readonly ICurrentListTracker _tracker = Substitute.For<ICurrentListTracker>();
    private readonly ILibraryState _library = Substitute.For<ILibraryState>();
    private readonly ILibraryCommands _commands = Substitute.For<ILibraryCommands>();
    private readonly RecordingDialogService _dialogs = new();
    private readonly FakeLogger<CurrentListSync> _logger = new();

    public ForCurrentListSync()
    {
        _session.Current.Returns("Mine");
        _session.CurrentName.Returns("Mine");
        _library.SavedActiveNames.Returns([]);
        _library.InstalledMods.Returns([]);
        _tracker.MissingNames.Returns([]);
        _commands.SaveChangesAsync().Returns(_ =>
        {
            _library.LoadOrderSaved += Raise.Event();
            return Task.FromResult(true);
        });
    }

    private CurrentListSync Sync() =>
        new(
            _session,
            new ModListComposer(),
            _tracker,
            _library,
            _commands,
            new ModListSaveReporter(_dialogs, NullLogger<ModListSaveReporter>.Instance),
            _logger);

    [Test]
    public async Task ASave_StoresTheCurrentListAsWritten()
    {
        using var sync = Sync();

        _library.LoadOrderSaved += Raise.Event();

        await _session.Received(1).PutAsCurrentAsync(Arg.Is<ModList>(list => list.Name == "Mine"), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ApplyingALoadedList_DoesNotWriteIt_AndTellsTheTracker()
    {
        using var sync = Sync();

        await sync.ApplyLoadedListAsync(new ModList("Mine", []));

        await _commands.Received(1).SaveChangesAsync();
        _tracker.Received(1).ListLoaded();
        await _session.DidNotReceive().PutAsCurrentAsync(Arg.Any<ModList>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SavingForANewList_DoesNotWriteTheSameListTwice_ButALaterSaveDoes()
    {
        using var sync = Sync();

        await sync.SaveForNewListAsync(new ModList("Mine", []));
        await _session.DidNotReceive().PutAsCurrentAsync(Arg.Any<ModList>(), Arg.Any<CancellationToken>());

        _library.LoadOrderSaved += Raise.Event();
        await _session.Received(1).PutAsCurrentAsync(Arg.Any<ModList>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AWriteThatFails_IsShownAsAnError()
    {
        _session.PutAsCurrentAsync(Arg.Any<ModList>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new IOException("disk full"));
        using var sync = Sync();

        _library.LoadOrderSaved += Raise.Event();

        await Assert.That(_dialogs.Shown.Single().Title).IsEqualTo("Can't save the mod lists");
    }

    [Test]
    public async Task AnUnexpectedFailure_IsLogged()
    {
        _session.PutAsCurrentAsync(Arg.Any<ModList>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new InvalidOperationException("unexpected"));
        using var sync = Sync();

        _library.LoadOrderSaved += Raise.Event();

        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Error);
        await Assert.That(_logger.LatestRecord.Exception).IsTypeOf<InvalidOperationException>();
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task AfterDispose_SavesAreNoLongerFollowed()
    {
        var sync = Sync();
        sync.Dispose();

        _library.LoadOrderSaved += Raise.Event();

        await _session.DidNotReceive().PutAsCurrentAsync(Arg.Any<ModList>(), Arg.Any<CancellationToken>());
    }
}