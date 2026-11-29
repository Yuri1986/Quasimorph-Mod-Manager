using QMM.Core.Storage.Exceptions;

namespace QMM.Tests.Integration.Storage.WhenLoadingJsonFileOnDisk;

public class ForCorruptFile : OnDiskStoreTestBase
{
    [Test]
    public async Task MovesItAside()
    {
        Directory.CreateDirectory(Folder);
        await File.WriteAllTextAsync(FilePath, "{ not json");

        var exception = await Assert.That(() => Store.LoadAsync(FilePath)).Throws<JsonFileCorruptException>();

        await Assert.That(File.Exists(FilePath)).IsFalse();
        await Assert.That(await File.ReadAllTextAsync(exception!.BackupPath)).IsEqualTo("{ not json");
    }
}