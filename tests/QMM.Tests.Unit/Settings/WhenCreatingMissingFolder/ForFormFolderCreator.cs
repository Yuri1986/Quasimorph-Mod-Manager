using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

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

    private FormFolderCreator Create() => new(_creator, _dialogs, _logger);

    private static FolderSettingViewModel Folder() => new(
        SettingKey.LogFolder,
        "Log folder",
        new TextSettingAccessor(_ => string.Empty, (_, _) => null, (f, _) => f),
        new ScriptedFilePicker(),
        new RecordingFolderOpener(),
        null);
}