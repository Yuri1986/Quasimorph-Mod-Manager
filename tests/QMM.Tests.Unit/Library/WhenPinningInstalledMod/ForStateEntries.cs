using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenPinningInstalledMod;

public class ForStateEntries
{
    private static readonly DateTimeOffset Published = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly GitHubModSource Source = new("NBKRedSpy", "QM_ExtraDeployChecks", "*.zip", "v1.5.5", Published, false, Pinned: true);

    private readonly IModStateStore _store = Substitute.For<IModStateStore>();
    private readonly ModPinning _pinning;

    public ForStateEntries()
    {
        _pinning = new ModPinning(_store, NullLogger<ModPinning>.Instance);
    }

    private void Stored(params ModStateEntry[] entries) =>
        _store.LoadAsync(Arg.Any<CancellationToken>())
            .Returns(entries.ToDictionary(entry => entry.Folder, StringComparer.Ordinal));

    private static ModStateEntry Entry(ModSource source) =>
        new("NBKRedSpy_QM_ExtraDeployChecks", "Extra Deploy Checks", "NBKRedSpy_QM_ExtraDeployChecks", source, null, Published);

    [Test]
    public async Task Unpin_StoresTheSourceUnpinned_AndKeepsEverythingElse()
    {
        var entry = Entry(Source);
        Stored(entry);

        var source = await _pinning.UnpinAsync(entry.Folder);

        await Assert.That(source).IsEqualTo(Source with { Pinned = false });
        await _store.Received(1).SetAsync(entry with { Source = Source with { Pinned = false } }, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Pin_StoresTheSourcePinnedToTheInstalledTag()
    {
        var entry = Entry(Source with { Pinned = false });
        Stored(entry);

        var source = await _pinning.PinAsync(entry.Folder);

        await Assert.That(source).IsEqualTo(Source);
        await Assert.That(((GitHubModSource)source!).Tag).IsEqualTo("v1.5.5");
        await _store.Received(1).SetAsync(entry with { Source = Source }, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task PinAWorkshopMod_StoresItsSourcePinned_AndKeepsItsBaseline()
    {
        var entry = Entry(new WorkshopModSource(3348894966)) with { Folder = "3348894966 Double Backpack Size", TimeUpdated = Published };
        Stored(entry);

        var source = await _pinning.PinAsync(entry.Folder);

        await Assert.That(source).IsEqualTo(new WorkshopModSource(3348894966, Pinned: true));
        await _store.Received(1).SetAsync(entry with { Source = new WorkshopModSource(3348894966, Pinned: true) }, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task UnpinAWorkshopMod_StoresItsSourceUnpinned()
    {
        var entry = Entry(new WorkshopModSource(3348894966, Pinned: true)) with { Folder = "3348894966" };
        Stored(entry);

        var source = await _pinning.UnpinAsync(entry.Folder);

        await Assert.That(source).IsEqualTo(new WorkshopModSource(3348894966));
        await _store.Received(1).SetAsync(entry with { Source = new WorkshopModSource(3348894966) }, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AFolderWithoutAGitHubOrWorkshopEntry_IsLeftAlone()
    {
        Stored(Entry(new ArchiveModSource("mod.zip", null, Published)) with { Folder = "Archive" });

        await Assert.That(await _pinning.UnpinAsync("Archive")).IsNull();
        await Assert.That(await _pinning.PinAsync("Missing")).IsNull();
        await _store.DidNotReceive().SetAsync(Arg.Any<ModStateEntry>(), Arg.Any<CancellationToken>());
    }
}