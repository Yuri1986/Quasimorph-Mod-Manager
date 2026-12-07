namespace QMM.Tests.Unit.Secrets.WhenStoringSecret;

/// <summary>
/// A <c>.tmp</c> file left by an earlier write that was cut off is replaced, not reused and not in the way.
/// </summary>
public sealed class ForAStaleTempFile : FileSecretStoreTestBase
{
    [Test]
    public async Task ReplacesItAndStoresTheNewValue()
    {
        FileSystem.Directory.CreateDirectory(FileSystem.Path.GetDirectoryName(SecretFile)!);
        FileSystem.File.WriteAllText(TempFile, TestFileSecretStore.Marker + "half a val");

        Store.Set(SecretName, "new value");

        await Assert.That(Store.Get(SecretName)).IsEqualTo("new value");
        await Assert.That(FileSystem.File.Exists(TempFile)).IsFalse();
    }
}