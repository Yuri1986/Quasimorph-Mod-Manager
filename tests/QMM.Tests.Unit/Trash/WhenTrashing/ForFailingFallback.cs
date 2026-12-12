using NSubstitute;

using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;
using QMM.Core.Trash.Models;
using QMM.Core.Trash.Services;
using QMM.Tests.Common.Trash.Services;

namespace QMM.Tests.Unit.Trash.WhenTrashing;

public class ForFailingFallback : TrashTestBase
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowsTrashFailed_WithEveryReason_AndLeavesTheFileInPlace(bool accessDenied)
    {
        var file = FileSystem.Path.Combine(ModsFolder, "modprefs.json.bak");
        FileSystem.File.WriteAllText(file, "backup");
        var trash = new FakeSystemTrash("Recycle Bin", FileSystem, failure: "failed");
        var fallback = Substitute.For<ITrashFallback>();
        Exception failure = accessDenied ? new UnauthorizedAccessException("denied") : new IOException("disk full");
        fallback.MoveToFallbackAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromException<TrashFallbackMove>(failure));

        var exception = await Assert.That(() => new TrashWithFallback([trash], fallback, FileSystem, TrashLogger)
                .MoveToTrashAsync(file, CancellationToken.None))
            .Throws<TrashFailedException>();

        await Assert.That(exception!.Message).Contains("Recycle Bin: failed");
        await Assert.That(exception.Message).Contains(failure.Message);
        await Assert.That(FileSystem.File.ReadAllText(file)).IsEqualTo("backup");
    }
}