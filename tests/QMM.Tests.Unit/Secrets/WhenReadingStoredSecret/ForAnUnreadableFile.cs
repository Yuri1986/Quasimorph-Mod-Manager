using Microsoft.Extensions.Logging;

namespace QMM.Tests.Unit.Secrets.WhenReadingStoredSecret;

public sealed class ForAnUnreadableFile : FileSecretStoreTestBase
{
    [Test]
    public async Task ReturnsNullAndLogsAWarning()
    {
        FileSystem.Directory.CreateDirectory(FileSystem.Path.GetDirectoryName(SecretFile)!);
        FileSystem.File.WriteAllText(SecretFile, "not a protected value");

        var value = Store.Get(SecretName);

        await Assert.That(value).IsNull();
        await Assert.That(Logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(Logger.LatestRecord.Exception).IsTypeOf<IOException>();
        await Assert.That(Logger.LatestRecord.Message).Contains(SecretName);
    }

    [Test]
    public async Task ReturnsNullWithoutLogging_WhenNothingIsStored()
    {
        var value = Store.Get(SecretName);

        await Assert.That(value).IsNull();
        await Assert.That(Logger.Collector.Count).IsEqualTo(0);
    }
}