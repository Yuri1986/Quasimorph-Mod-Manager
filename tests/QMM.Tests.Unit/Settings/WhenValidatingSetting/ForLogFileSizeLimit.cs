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
    [Arguments(0L, "0 kB")]
    [Arguments(1047552L, "1023 kB")]
    [Arguments(1048575L, "1048575 bytes")]
    [Arguments(1073741825L, "1073741825 bytes")]
    [Arguments(2147483648L, "2097152 kB")]
    public async Task SizeOutside1MbTo1Gb_IsInvalidAndNamedInKilobytes(long bytes, string shown)
    {
        var result = Validate(SettingKey.LogFileSizeLimitBytes, new QmmSettings { LogFileSizeLimitBytes = bytes });

        await Assert.That(result.Reason)
            .IsEqualTo($"Log file size limit (kB): {shown} is outside 1 MB to 1 GB (1024 to 1048576 kB)");
    }
}