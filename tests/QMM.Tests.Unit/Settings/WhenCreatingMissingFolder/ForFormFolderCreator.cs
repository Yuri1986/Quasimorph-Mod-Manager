using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.App.Dialogs.Abstractions;

using QMM.App.Settings.Models;
using QMM.App.Settings.Services;
using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Settings.WhenCreatingMissingFolder;

public class ForFormFolderCreator
{
    private readonly IMissingFolderCreator _creator = Substitute.For<IMissingFolderCreator>();
    private readonly RecordingDialogService _dialogs = new();
    private readonly FakeLogger<FormFolderCreator> _logger = new();
    private readonly QmmSettings _draft = new();

    [Test]
    public async Task ACreatedFolder_IsLogged()
    {
        _creator.CreateFolder(_draft, SettingKey.LogFolder).Returns(new SettingValidationResult(SettingKey.LogFolder, true, null, null));

        await Create().CreateAsync(_draft, Folder());

        await Assert.That(_dialogs.Shown).IsEmpty();
        await Assert.That(_logger.LatestRecord.Message).IsEqualTo("Created the Log folder folder");
    }

    [Test]
    public async Task AFolderThatCantBeCreated_IsShown()
    {
        _creator.CreateFolder(_draft, SettingKey.LogFolder)
            .Returns(new SettingValidationResult(SettingKey.LogFolder, false, "Log folder: access denied", null));

        await Create().CreateAsync(_draft, Folder());

        await Assert.That(_dialogs.Shown).HasSingleItem();
        await Assert.That(_dialogs.Shown[0].Title).IsEqualTo("Can't create the folder");
        await Assert.That(_dialogs.Shown[0].Message).IsEqualTo("Log folder: access denied");
    }

    [Test]
    public async Task AFailingErrorDialog_IsLoggedOnce_AndNotThrown()
    {
        // Review PA-A3: the form calls this from the "Create folder" button's event, where an exception went unhandled.
        _creator.CreateFolder(_draft, SettingKey.LogFolder)
            .Returns(new SettingValidationResult(SettingKey.LogFolder, false, "Log folder: access denied", null));
        var dialogs = Substitute.For<IDialogService>();
        dialogs.ShowErrorAsync(Arg.Any<string>(), Arg.Any<string>()).ThrowsAsync(new InvalidOperationException("no window"));

        await new FormFolderCreator(_creator, dialogs, _logger).CreateAsync(_draft, Folder());

        await Assert.That(_logger.Collector.GetSnapshot().Count(r => r.Level == LogLevel.Error)).IsEqualTo(1);
        await Assert.That(_logger.LatestRecord.Exception).IsTypeOf<InvalidOperationException>();
        await dialogs.ReceivedWithAnyArgs(1).ShowErrorAsync(default!, default!);
    }

    [Test]
    public async Task AnUnexpectedFailure_IsLoggedOnce_AndNotThrown()
    {
        _creator.CreateFolder(_draft, SettingKey.LogFolder).Throws(new InvalidOperationException("broken"));

        await Create().CreateAsync(_draft, Folder());

        await Assert.That(_logger.Collector.GetSnapshot().Count(r => r.Level == LogLevel.Error)).IsEqualTo(1);
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task ACancellation_IsPassedOn_NotLogged()
    {
        _creator.CreateFolder(_draft, SettingKey.LogFolder)
            .Returns(new SettingValidationResult(SettingKey.LogFolder, false, "Log folder: access denied", null));
        var dialogs = Substitute.For<IDialogService>();
        dialogs.ShowErrorAsync(Arg.Any<string>(), Arg.Any<string>()).ThrowsAsync(new OperationCanceledException());

        await Assert.That(() => new FormFolderCreator(_creator, dialogs, _logger).CreateAsync(_draft, Folder()))
            .Throws<OperationCanceledException>();

        await Assert.That(_logger.Collector.GetSnapshot().Count(r => r.Level == LogLevel.Error)).IsEqualTo(0);
    }

    private FormFolderCreator Create() => new(_creator, _dialogs, _logger);

    private static FolderSettingViewModel Folder() => new(
        SettingKey.LogFolder,
        "Log folder",
        new TextSettingAccessor(_ => string.Empty, (_, _) => null, (f, _) => f),
        new ScriptedFilePicker(),
        new RecordingFolderOpener(),
        null);
}