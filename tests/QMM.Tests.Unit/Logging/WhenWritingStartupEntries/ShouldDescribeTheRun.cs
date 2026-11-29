namespace QMM.Tests.Unit.Logging.WhenWritingStartupEntries;

public class ShouldDescribeTheRun : StartupLogTestBase
{
    [Test]
    public async Task VersionAndEnvironmentFirst()
    {
        var messages = Write();

        await Assert.That(messages[0]).IsEqualTo("QMM 1.2.3 starting");
        await Assert.That(messages[1]).IsEqualTo("OS TestOS 1.0, RID test-x64, .NET 10.0.0");
    }

    [Test]
    public async Task EverySettingByName()
    {
        Settings.GameFolder = PathUnderRoot("game");

        var messages = Write();

        await Assert.That(messages).Contains($"Setting GameFolder = {Settings.GameFolder}");
        await Assert.That(messages).Contains("Setting GameProcessNames = Quasimorph.exe, Quasimorph");
        await Assert.That(messages).Contains("Setting LogLevel = Information");
        await Assert.That(messages).Contains("Setting LogFileSizeLimitBytes = 1048576");
        await Assert.That(messages.Count(m => m.StartsWith("Setting ", StringComparison.Ordinal)))
            .IsEqualTo(Enum.GetValues<QMM.Core.Settings.Models.SettingKey>().Length);
    }
}