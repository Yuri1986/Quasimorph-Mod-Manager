using QMM.Core.Storage.Services;

namespace QMM.Tests.Unit.Secrets.WhenStoringSecret;

/// <summary>
/// A temporary file left by an earlier write that was cut off is deleted, not reused and not in the way.
/// </summary>
public sealed class ForAStaleTempFile : FileSecretStoreTestBase
{
    [Test]
    public async Task DeletesItAndStoresTheNewValue()
    {
        FileSystem.Directory.CreateDirectory(FileSystem.Path.GetDirectoryName(SecretFile)!);
        var stale = SecretFile + AtomicFileWriter.TemporarySuffix + "0123456789abcdef0123456789abcdef";
        FileSystem.File.WriteAllText(stale, TestFileSecretStore.Marker + "half a val");

        Store.Set(SecretName, "new value");

        await Assert.That(Store.Get(SecretName)).IsEqualTo("new value");
        await Assert.That(TemporaryFiles()).IsEmpty();
    }

    [Test]
    public async Task UsesTheTemporaryFileSuffixOfTheAtomicFileWriter()
    {
        Store.WrittenFiles.Clear();

        Store.Set(SecretName, "new value");

        var written = Store.WrittenFiles.Single();
        await Assert.That(written).StartsWith(SecretFile + AtomicFileWriter.TemporarySuffix);
        await Assert.That(written.Length).IsEqualTo((SecretFile + AtomicFileWriter.TemporarySuffix).Length + 32);
    }

    [Test]
    public async Task AFolderThatCantBeListed_DoesntStopTheWrite()
    {
        // Looking for leftovers is best effort.
        FileSystem.EnumerateFilesFault = _ => new IOException("The folder is busy.");

        Store.Set(SecretName, "new value");

        await Assert.That(Store.Get(SecretName)).IsEqualTo("new value");
    }
}