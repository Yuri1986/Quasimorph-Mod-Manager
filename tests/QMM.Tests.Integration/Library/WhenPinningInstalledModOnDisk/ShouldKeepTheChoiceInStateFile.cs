using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Tests.Integration.Installation;

namespace QMM.Tests.Integration.Library.WhenPinningInstalledModOnDisk;

/// <summary>
/// Pin and Unpin through the real <c>state.json</c> store on a real disk (both OSes in CI): the choice survives a fresh
/// read of the file, and the rest of the entry is kept.
/// </summary>
public sealed class ShouldKeepTheChoiceInStateFile : OnDiskInstallTestBase
{
    private const string Folder = "NBKRedSpy_QM_ExtraDeployChecks";

    private static readonly GitHubModSource Pinned = new(
        "NBKRedSpy",
        "QM_ExtraDeployChecks",
        "QM_ExtraDeployChecks.zip",
        "v1.5.5",
        new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero),
        false,
        Pinned: true);

    private ModPinning NewPinning() => new(Pipeline.StateStore, NullLogger<ModPinning>.Instance);

    [Test]
    public async Task UnpinThenPin_RoundTripsThroughTheFile()
    {
        var entry = new ModStateEntry(Folder, "Extra Deploy Checks", Folder, Pinned, null, new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero));
        await Pipeline.StateStore.SetAsync(entry);

        await NewPinning().UnpinAsync(Folder);
        var afterUnpin = (await Pipeline.StateStore.LoadAsync())[Folder];

        await Assert.That(afterUnpin).IsEqualTo(entry with { Source = Pinned with { Pinned = false } });

        await NewPinning().PinAsync(Folder);
        var afterPin = (await Pipeline.StateStore.LoadAsync())[Folder];

        await Assert.That(afterPin).IsEqualTo(entry);
    }

    [Test]
    public async Task PinThenUnpinAWorkshopMod_RoundTripsThroughTheFile_AndKeepsTheBaseline()
    {
        const string workshopFolder = "3348894966 Double Backpack Size";
        var baseline = new DateTimeOffset(2025, 6, 7, 8, 9, 10, TimeSpan.Zero);
        var entry = new ModStateEntry(
            workshopFolder,
            "Double Backpack Size",
            "DoubleBackpackSize",
            new WorkshopModSource(3348894966),
            baseline,
            new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero));
        await Pipeline.StateStore.SetAsync(entry);

        await NewPinning().PinAsync(workshopFolder);
        var afterPin = (await Pipeline.StateStore.LoadAsync())[workshopFolder];

        await Assert.That(afterPin).IsEqualTo(entry with { Source = new WorkshopModSource(3348894966, Pinned: true) });

        await NewPinning().UnpinAsync(workshopFolder);
        var afterUnpin = (await Pipeline.StateStore.LoadAsync())[workshopFolder];

        await Assert.That(afterUnpin).IsEqualTo(entry);
    }
}