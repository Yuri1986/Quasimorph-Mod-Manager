using System.IO.Abstractions.TestingHelpers;

using QMM.Core.ModPrefs.Exceptions;
using QMM.Tests.Unit.Installation;

namespace QMM.Tests.Unit.ModPrefs.WhenReadingModPrefs;

public class ForLockedFile : InstallTestBase
{
    [Test]
    public async Task LoadThrowsUnreadable_WithThePathAndTheCause()
    {
        Pipeline.WriteModPrefs("""{ "Order": ["A"] }""");
        FileSystem.GetFile(Pipeline.ModPrefsFile).AllowedFileShare = FileShare.None;

        var exception = await Assert.ThrowsAsync<ModPrefsUnreadableException>(() => Pipeline.ModPrefs.LoadAsync());

        await Assert.That(exception!.Path).IsEqualTo(Pipeline.ModPrefsFile);
        await Assert.That(exception.InnerException).IsTypeOf<IOException>();
    }

    [Test]
    public async Task UpdateThrowsUnreadable_AndLeavesTheFile()
    {
        Pipeline.WriteModPrefs("""{ "Order": ["A"] }""");
        var file = FileSystem.GetFile(Pipeline.ModPrefsFile);
        file.AllowedFileShare = FileShare.None;

        var exception = await Assert.ThrowsAsync<ModPrefsUnreadableException>(
            () => Pipeline.ModPrefs.UpdateAsync(order => order with { Order = ["B"] }));

        await Assert.That(exception!.Path).IsEqualTo(Pipeline.ModPrefsFile);
        file.AllowedFileShare = FileShare.Read;
        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo("""{ "Order": ["A"] }""");
    }
}