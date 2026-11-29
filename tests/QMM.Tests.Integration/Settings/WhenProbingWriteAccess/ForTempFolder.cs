using System.IO.Abstractions;

using QMM.Core.Settings.Services;

namespace QMM.Tests.Integration.Settings.WhenProbingWriteAccess;

public class ForTempFolder : OnDiskSettingsTestBase
{
    [Test]
    public async Task ItIsWritableAndLeftClean()
    {
        var canWrite = new WriteAccessProbe(new FileSystem()).CanWrite(TempRoot);

        await Assert.That(canWrite).IsTrue();
        await Assert.That(Directory.EnumerateFileSystemEntries(TempRoot)).IsEmpty();
    }

    [Test]
    public async Task MissingFolder_IsNotWritable()
    {
        var canWrite = new WriteAccessProbe(new FileSystem()).CanWrite(Path.Combine(TempRoot, "missing"));

        await Assert.That(canWrite).IsFalse();
    }
}