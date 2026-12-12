namespace QMM.Tests.Unit.Storage.WhenSavingJsonFile;

public class ForTemporaryFile : JsonFileStoreTestBase
{
    [Test]
    public async Task TheTemporaryFile_CarriesQmmsSuffix_LikeEveryOtherAtomicWrite()
    {
        string? temporary = null;
        FileSystem.MoveFault = (source, destination) =>
        {
            if (destination == FilePath)
            {
                temporary = FileSystem.Path.GetFileName(source);
            }

            return null;
        };

        await Store<SampleDocument>().SaveAsync(FilePath, new SampleDocument("New", 1));

        await Assert.That(temporary).StartsWith("state.json.qmm-tmp-");
    }
}