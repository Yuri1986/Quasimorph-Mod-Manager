using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenValidatingSetting;

public class ForLogFileSizeLimit : ValidatorTestBase
{
    [Test]
    [Arguments(1048576L)]
    [Arguments(10485760L)]
    [Arguments(1073741824L)]
    public async Task SizeFrom1MbTo1Gb_IsValid(long bytes)
    {
        var result = Validate(SettingKey.LogFileSizeLimitBytes, new QmmSettings { LogFileSizeLimitBytes = bytes });

        await Assert.That(result.IsValid).IsTrue();
    }

    [Test]
    [Arguments(0L)]
    [Arguments(1048575L)]
    [Arguments(1073741825L)]
    public async Task SizeOutside1MbTo1Gb_IsInvalid(long bytes)
    {
        var result = Validate(SettingKey.LogFileSizeLimitBytes, new QmmSettings { LogFileSizeLimitBytes = bytes });

        await Assert.That(result.Reason)
            .IsEqualTo($"Log file size limit: {bytes} bytes is outside 1 MB to 1 GB (1048576 to 1073741824 bytes)");
    }
}