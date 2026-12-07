using QMM.Core.Settings.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Settings.WhenProbingWriteAccess;

public class ForProbeFileThatCannotBeDeleted
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheFolderStillCountsAsWritable(bool accessDenied)
    {
        var fileSystem = new FakeFileSystem();
        var folder = fileSystem.Path.Combine(fileSystem.Path.GetTempPath(), "qmm-probe");
        fileSystem.Directory.CreateDirectory(folder);
        fileSystem.DeleteFault = _ => accessDenied ? new UnauthorizedAccessException("denied") : new IOException("in use");

        var canWrite = new WriteAccessProbe(fileSystem).CanWrite(folder);

        await Assert.That(canWrite).IsTrue();
    }
}