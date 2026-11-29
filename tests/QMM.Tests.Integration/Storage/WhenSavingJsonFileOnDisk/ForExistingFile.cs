namespace QMM.Tests.Integration.Storage.WhenSavingJsonFileOnDisk;

public class ForExistingFile : OnDiskStoreTestBase
{
    [Test]
    public async Task ReplacesIt_AndLeavesNoTemporaryFile()
    {
        await Store.SaveAsync(FilePath, new DiskDocument("Old"));

        await Store.SaveAsync(FilePath, new DiskDocument("New"));

        await Assert.That(await Store.LoadAsync(FilePath)).IsEqualTo(new DiskDocument("New"));
        await Assert.That(Directory.GetFiles(Folder)).IsEquivalentTo([FilePath]);
    }
}