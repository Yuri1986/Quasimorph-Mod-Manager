namespace QMM.Tests.Unit.Storage.WhenCopyingJsonFileAside;

/// <summary>
/// CS-A4: a file that a caller could use only in part is copied under the name a corrupt file gets, and stays.
/// </summary>
public class ShouldUseTheCorruptBackupName : JsonFileStoreTestBase
{
    private const string Content = """{ "schemaVersion": 1, "name": "x" }""";

    [Test]
    public async Task TheCopyHasTheContent_AndTheFileStays()
    {
        WriteFile(Content);

        var backupPath = Store<SampleDocument>().CopyAside(FilePath);

        await Assert.That(backupPath).IsEqualTo(FilePath + CorruptSuffix);
        await Assert.That(FileSystem.File.ReadAllText(backupPath)).IsEqualTo(Content);
        await Assert.That(ReadFile()).IsEqualTo(Content);
    }

    [Test]
    public async Task ATakenName_GetsANumber()
    {
        WriteFile(Content);
        FileSystem.File.WriteAllText(FilePath + CorruptSuffix, "older");

        var backupPath = Store<SampleDocument>().CopyAside(FilePath);

        await Assert.That(backupPath).IsEqualTo(FilePath + CorruptSuffix + "_1");
        await Assert.That(FileSystem.File.ReadAllText(FilePath + CorruptSuffix)).IsEqualTo("older");
    }
}