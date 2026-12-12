using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Help.ViewModels;
using QMM.App.Shell.Services;
using QMM.Core.GitHub.Services;
using QMM.Core.Library.Services;
using QMM.Core.Logging.Models;
using QMM.Core.Shell.Exceptions;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenUsingMenuCommands;

public class ForHelpItems
{
    private static readonly string LogFolder = Path.Combine(Path.GetTempPath(), "qmm-help", "logs");

    [Test]
    public async Task CheckForQmmUpdates_RunsTheSelfUpdateCheck()
    {
        var builder = new MainWindowViewModelBuilder();

        builder.Build().TopBar.HelpMenu.CheckForQmmUpdatesCommand.Execute(null);

        await Assert.That(builder.SelfUpdate.Checks).IsEqualTo(1);
    }

    [Test]
    public async Task OpenLogFolder_OpensThisRunsLogFolder()
    {
        var builder = new MainWindowViewModelBuilder();
        builder.LogSession.Target = new LogTarget(LogFolder, LogTargetStatus.Configured, null);

        builder.Build().TopBar.HelpMenu.OpenLogFolderCommand.Execute(null);

        await Assert.That(builder.Folders.Opened).IsEquivalentTo([LogFolder]);
    }

    [Test]
    public async Task OpenLogFolder_WithoutLogFile_SaysWhy()
    {
        var builder = new MainWindowViewModelBuilder();
        builder.LogSession.Target = new LogTarget(null, LogTargetStatus.None, "No writable log folder.");

        builder.Build().TopBar.HelpMenu.OpenLogFolderCommand.Execute(null);

        await Assert.That(builder.Folders.Opened).IsEmpty();
        await Assert.That(builder.Dialogs.Shown.Single().Message)
            .IsEqualTo("This run doesn't write a log file. No writable log folder.");
    }

    [Test]
    public async Task About_ShowsVersionRepositoryAndLicense()
    {
        var builder = new MainWindowViewModelBuilder();

        builder.Build().TopBar.HelpMenu.AboutCommand.Execute(null);

        var about = (AboutViewModel)builder.Dialogs.Shown.Single().ViewModel!;
        await Assert.That(about.Title).IsEqualTo("About QMM");
        await Assert.That(about.Version).IsEqualTo("1.2.3");
        await Assert.That(about.RepositoryUrl.AbsoluteUri)
            .IsEqualTo("https://github.com/Yuri1986/Quasimorph-Mod-Manager");
        await Assert.That(AboutViewModel.License).IsEqualTo("MIT License");
    }

    [Test]
    public async Task About_RepositoryLinkOpensTheBrowser()
    {
        var shell = new RecordingShellLauncher();
        var about = new AboutViewModel("1.2.3", new PageOpener(shell, new RecordingDialogService(), NullLogger<PageOpener>.Instance), new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()));

        await ((IAsyncRelayCommand)about.OpenRepositoryCommand).ExecuteAsync(null);

        await Assert.That(shell.Opened).IsEquivalentTo(["https://github.com/Yuri1986/Quasimorph-Mod-Manager"]);
    }

    [Test]
    public async Task About_ALinkThatFailsSaysWhy()
    {
        var shell = new RecordingShellLauncher { Failure = new ShellLaunchException("No browser.") };
        var about = new AboutViewModel("1.2.3", new PageOpener(shell, new RecordingDialogService(), NullLogger<PageOpener>.Instance), new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()));

        await ((IAsyncRelayCommand)about.OpenRepositoryCommand).ExecuteAsync(null);

        await Assert.That(about.LinkError).IsEqualTo("No browser.");
    }
}