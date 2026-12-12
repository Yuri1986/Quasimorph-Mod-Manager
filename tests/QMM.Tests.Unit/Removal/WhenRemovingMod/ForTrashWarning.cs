using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Removal.Services;
using QMM.Core.Settings.Services;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Models;
using QMM.Tests.Unit.Installation;

namespace QMM.Tests.Unit.Removal.WhenRemovingMod;

/// <summary>
/// The trash took the folder but left part of the original behind: the mod counts as removed, and the user learns
/// what is left.
/// </summary>
public class ForTrashWarning : InstallTestBase
{
    [Test]
    public async Task TheModIsRemoved_AndTheTrashWarningIsPassedOn()
    {
        Pipeline.InstallManually("ModA", "ModA");
        var trash = Substitute.For<ITrash>();
        trash.MoveToTrashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(
            new TrashResult(TrashDestination.FallbackFolder, "fallback", [], "Part of ModA is left."));
        var remover = new ModRemover(
            Pipeline.Settings,
            new ModsFolderResolver(FileSystem),
            Pipeline.Scanner,
            Pipeline.StateStore,
            trash,
            Pipeline.ModPrefs,
            Pipeline.UpdateStatuses,
            Pipeline.Location,
            NullLogger<ModRemover>.Instance);

        var result = await remover.RemoveAsync("ModA");

        await Assert.That(result.Warnings).IsEquivalentTo(["Part of ModA is left."]);
    }
}