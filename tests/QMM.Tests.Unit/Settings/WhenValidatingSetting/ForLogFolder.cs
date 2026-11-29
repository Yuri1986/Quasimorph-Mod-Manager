using NSubstitute;

using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

public class ForLogFolder : ValidatorTestBase
{
    [Test]
    public async Task ExistingWritableFolder_IsValid()
    {
        var logs = CreateFolder("logs");

        var result = Validate(SettingKey.LogFolder, new QmmSettings { LogFolder = logs });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task MissingFolderUnderWritableParent_IsValid()
    {
        CreateFolder("app-data");

        var result = Validate(SettingKey.LogFolder, new QmmSettings { LogFolder = PathUnderRoot("app-data", "a", "logs") });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task ExistingReadOnlyFolder_IsInvalid()
    {
        var logs = CreateFolder("logs");
        Probe.CanWrite(logs).Returns(false);

        var result = Validate(SettingKey.LogFolder, new QmmSettings { LogFolder = logs });

        await Assert.That(result.Reason).IsEqualTo($"Log folder: {logs} isn't writable");
    }

    [Test]
    public async Task MissingFolderUnderReadOnlyParent_IsInvalid()
    {
        var parent = CreateFolder("read-only");
        Probe.CanWrite(parent).Returns(false);
        var logs = FileSystem.Path.Combine(parent, "logs");

        var result = Validate(SettingKey.LogFolder, new QmmSettings { LogFolder = logs });

        await Assert.That(result.Reason).IsEqualTo($"Log folder: {logs} doesn't exist and can't be created");
    }

    [Test]
    public async Task RelativePath_IsInvalid()
    {
        var result = Validate(SettingKey.LogFolder, new QmmSettings { LogFolder = "logs" });

        await Assert.That(result.Reason).IsEqualTo("Log folder: logs isn't an absolute path");
    }
}