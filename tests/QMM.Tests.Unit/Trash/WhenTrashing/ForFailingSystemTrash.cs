using Microsoft.Extensions.Logging;

using NSubstitute;

using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Models;
using QMM.Core.Trash.Services;
using QMM.Tests.Common.Trash.Services;

namespace QMM.Tests.Unit.Trash.WhenTrashing;

public class ForFailingSystemTrash : TrashTestBase
{
    [Test]
    public async Task MovesTheFolderToTheFallback_AndReportsWhereItWent()
    {
        var folder = CreateModFolder("Mod");
        var trash = new FakeSystemTrash("Recycle Bin", FileSystem, failure: "network drive");

        var result = await new TrashWithFallback([trash], Fallback, FileSystem, TrashLogger)
            .MoveToTrashAsync(folder, CancellationToken.None);

        var expected = FallbackPath(DefaultStamp, "Mod");
        await Assert.That(result).IsEquivalentTo(
            new TrashResult(TrashDestination.FallbackFolder, expected, ["Recycle Bin: network drive"], null));
        await Assert.That(FileSystem.Directory.Exists(folder)).IsFalse();
        await Assert.That(FileSystem.File.ReadAllText(FileSystem.Path.Combine(expected, "data", "items.txt")))
            .IsEqualTo("items");
    }

    [Test]
    public async Task UsesTheFallback_WhenTheOsHasNoSystemTrash()
    {
        var folder = CreateModFolder("Mod");

        var result = await new TrashWithFallback([], Fallback, FileSystem, TrashLogger)
            .MoveToTrashAsync(folder, CancellationToken.None);

        await Assert.That(result.Destination).IsEqualTo(TrashDestination.FallbackFolder);
    }

    [Test]
    public async Task LogsOneWarning_WithWhyEachSystemTrashFailed_AndWhereTheFolderWent()
    {
        var folder = CreateModFolder("Mod");
        var first = new FakeSystemTrash("Recycle Bin", FileSystem, failure: "network drive");
        var second = new FakeSystemTrash("gio trash", FileSystem, failure: "no trash on this mount");

        await new TrashWithFallback([first, second], Fallback, FileSystem, TrashLogger)
            .MoveToTrashAsync(folder, CancellationToken.None);

        var warning = TrashLogger.Collector.GetSnapshot().Single(record => record.Level >= LogLevel.Warning);
        await Assert.That(warning.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(warning.Message).Contains(folder);
        await Assert.That(warning.Message).Contains(FallbackPath(DefaultStamp, "Mod"));
        await Assert.That(warning.Message).Contains("Recycle Bin: network drive");
        await Assert.That(warning.Message).Contains("gio trash: no trash on this mount");
    }

    [Test]
    public async Task PassesOnTheFallbacksWarning()
    {
        var folder = CreateModFolder("Mod");
        var fallback = Substitute.For<ITrashFallback>();
        fallback.MoveToFallbackAsync(folder, Arg.Any<CancellationToken>())
            .Returns(new TrashFallbackMove("moved", "Part of the original is left."));

        var result = await new TrashWithFallback([], fallback, FileSystem, TrashLogger)
            .MoveToTrashAsync(folder, CancellationToken.None);

        await Assert.That(result.FallbackPath).IsEqualTo("moved");
        await Assert.That(result.Warning).IsEqualTo("Part of the original is left.");
    }
}