using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Shell.Services;
using QMM.Core.Shell.Exceptions;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenOpeningFolderFromMenu;

public class ForFailingOpener
{
    [Test]
    public async Task ShowsWhyInAnErrorDialog()
    {
        var shell = new RecordingShellLauncher { Failure = new ShellLaunchException("xdg-open isn't installed.") };
        var dialogs = new RecordingDialogService();

        await new FolderOpener(shell, dialogs, NullLogger<FolderOpener>.Instance).OpenAsync("folder", "the log folder");

        var dialog = dialogs.Shown.Single();
        await Assert.That(dialog.Title).IsEqualTo("Can't open the log folder");
        await Assert.That(dialog.Message).IsEqualTo("xdg-open isn't installed.");
    }

    [Test]
    public async Task ForAMissingFolderToo()
    {
        var shell = new RecordingShellLauncher { Failure = new DirectoryNotFoundException("The folder x doesn't exist.") };
        var dialogs = new RecordingDialogService();

        await new FolderOpener(shell, dialogs, NullLogger<FolderOpener>.Instance).OpenAsync("x", "the mods folder");

        await Assert.That(dialogs.Shown.Single().Message).IsEqualTo("The folder x doesn't exist.");
    }
}