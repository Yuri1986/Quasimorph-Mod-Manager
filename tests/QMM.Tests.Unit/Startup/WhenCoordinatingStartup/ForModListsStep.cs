using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.ViewModels;
using QMM.App.Queue.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.App.Startup.Services;
using QMM.Core.Library.Abstractions;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.Queue.Abstractions;

namespace QMM.Tests.Unit.Startup.WhenCoordinatingStartup;

public class ForModListsStep
{
    [Test]
    public async Task TheExitTokenReachesTheModListsRead()
    {
        var session = Substitute.For<IModListSession>();
        using var exiting = new CancellationTokenSource();
        using var modLists = new ModListMenuViewModel(
            session,
            Substitute.For<IModListComposer>(),
            Substitute.For<IModListFiles>(),
            Substitute.For<ILibraryState>(),
            Substitute.For<ILibraryCommands>(),
            Substitute.For<IDialogService>(),
            Substitute.For<IFilePickerService>(),
            Substitute.For<IModInputClassifier>(),
            Substitute.For<IAddToQueueWorkflow>(),
            Substitute.For<IStatusNotes>(),
            Substitute.For<IShortListFormatter>(),
            Substitute.For<IModPageLinks>(),
            NullLogger<ModListMenuViewModel>.Instance);

        await new ModListsStartupStep(modLists).RunAsync(exiting.Token);

        await session.Received(1).LoadAsync(exiting.Token);
    }
}