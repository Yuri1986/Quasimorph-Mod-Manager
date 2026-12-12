using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.ViewModels;
using QMM.App.Shell.Abstractions;
using QMM.App.Startup.Services;
using QMM.Core.ModLists.Abstractions;

namespace QMM.Tests.Unit.Startup.WhenCoordinatingStartup;

public class ForModListsStep
{
    [Test]
    public async Task TheExitTokenReachesTheModListsRead_AndTheTrackerStarts()
    {
        var session = Substitute.For<IModListSession>();
        var tracker = Substitute.For<ICurrentListTracker>();
        using var exiting = new CancellationTokenSource();
        using var modLists = new ModListMenuViewModel(
            session,
            Substitute.For<IModListComposer>(),
            Substitute.For<IModListFileTransfer>(),
            Substitute.For<IMissingModsOffer>(),
            tracker,
            Substitute.For<ILibraryState>(),
            Substitute.For<ILibraryCommands>(),
            Substitute.For<IDialogService>(),
            Substitute.For<IStatusNotes>(),
            NullLogger<ModListMenuViewModel>.Instance);

        await new ModListsStartupStep(modLists, tracker).RunAsync(exiting.Token);

        await session.Received(1).LoadAsync(exiting.Token);
        tracker.Received(1).Start();
    }
}