using NSubstitute;

using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

public class ForSteamCmdFolder : ValidatorTestBase
{
    [Test]
    public async Task FolderWithThePlatformExecutable_IsValid()
    {
        var steamCmd = CreateFolder("steamcmd");
        CreateFile(steamCmd, "steamcmd.sh");

        var result = Validate(SettingKey.SteamCmdFolder, new QmmSettings { SteamCmdFolder = steamCmd });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    public async Task FolderWithAnotherPlatformsExecutable_IsInvalid()
    {
        SteamCmd.ExecutableName.Returns("steamcmd.exe");
        var steamCmd = CreateFolder("steamcmd");
        CreateFile(steamCmd, "steamcmd.sh");

        var result = Validate(SettingKey.SteamCmdFolder, new QmmSettings { SteamCmdFolder = steamCmd });

        await Assert.That(result.Reason).IsEqualTo($"SteamCMD folder: {steamCmd} doesn't contain steamcmd.exe");
    }

    [Test]
    public async Task MissingFolder_IsInvalid()
    {
        var steamCmd = PathUnderRoot("steamcmd");

        var result = Validate(SettingKey.SteamCmdFolder, new QmmSettings { SteamCmdFolder = steamCmd });

        await Assert.That(result.Reason).IsEqualTo($"SteamCMD folder: {steamCmd} doesn't exist");
    }

    [Test]
    public async Task NotSet_IsInvalid()
    {
        var result = Validate(SettingKey.SteamCmdFolder, new QmmSettings());

        await Assert.That(result.Reason).IsEqualTo("SteamCMD folder: not set");
    }
}