using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenPinningInstalledMod;

public class ForStateEntries : LibraryTestBase, IDisposable
{
    private static readonly DateTimeOffset Published = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly GitHubModSource Source = new("NBKRedSpy", "QM_ExtraDeployChecks", "*.zip", "v1.5.5", Published, false, Pinned: true);

    private readonly ModStateStore _store;
    private readonly ModPinning _pinning;

    public ForStateEntries()
    {
        _store = CreateStateStore();
        _pinning = new ModPinning(_store, NullLogger<ModPinning>.Instance);
    }

    public void Dispose()
    {
        _store.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task StoredAsync(params ModStateEntry[] entries)
    {
        foreach (var entry in entries)
        {
            await _store.SetAsync(entry);
        }
    }

    private async Task<ModStateEntry> ReadAsync(string folder) => (await _store.LoadAsync())[folder];

    private static ModStateEntry Entry(ModSource source) =>
        new("NBKRedSpy_QM_ExtraDeployChecks", "Extra Deploy Checks", "NBKRedSpy_QM_ExtraDeployChecks", source, null, Published);

    [Test]
    public async Task Unpin_StoresTheSourceUnpinned_AndKeepsEverythingElse()
    {
        var entry = Entry(Source);
        await StoredAsync(entry);

        var source = await _pinning.UnpinAsync(entry.Folder);

        await Assert.That(source).IsEqualTo(Source with { Pinned = false });
        await Assert.That(await ReadAsync(entry.Folder)).IsEqualTo(entry with { Source = Source with { Pinned = false } });
    }

    [Test]
    public async Task Pin_StoresTheSourcePinnedToTheInstalledTag()
    {
        var entry = Entry(Source with { Pinned = false });
        await StoredAsync(entry);

        var source = await _pinning.PinAsync(entry.Folder);

        await Assert.That(source).IsEqualTo(Source);
        await Assert.That(((GitHubModSource)source!).Tag).IsEqualTo("v1.5.5");
        await Assert.That(await ReadAsync(entry.Folder)).IsEqualTo(entry with { Source = Source });
    }

    [Test]
    public async Task PinAWorkshopMod_StoresItsSourcePinned_AndKeepsItsBaseline()
    {
        var entry = Entry(new WorkshopModSource(3348894966)) with { Folder = "3348894966 Double Backpack Size", TimeUpdated = Published };
        await StoredAsync(entry);

        var source = await _pinning.PinAsync(entry.Folder);

        await Assert.That(source).IsEqualTo(new WorkshopModSource(3348894966, Pinned: true));
        await Assert.That(await ReadAsync(entry.Folder)).IsEqualTo(entry with { Source = new WorkshopModSource(3348894966, Pinned: true) });
    }

    [Test]
    public async Task UnpinAWorkshopMod_StoresItsSourceUnpinned()
    {
        var entry = Entry(new WorkshopModSource(3348894966, Pinned: true)) with { Folder = "3348894966" };
        await StoredAsync(entry);

        var source = await _pinning.UnpinAsync(entry.Folder);

        await Assert.That(source).IsEqualTo(new WorkshopModSource(3348894966));
        await Assert.That(await ReadAsync(entry.Folder)).IsEqualTo(entry with { Source = new WorkshopModSource(3348894966) });
    }

    [Test]
    public async Task AFolderWithoutAGitHubOrWorkshopEntry_IsLeftAlone()
    {
        var archive = Entry(new ArchiveModSource("mod.zip", null, Published)) with { Folder = "Archive" };
        await StoredAsync(archive);
        var before = FileSystem.File.GetLastWriteTimeUtc(StateFile);
        FileSystem.File.SetLastWriteTimeUtc(StateFile, before.AddDays(-1));

        await Assert.That(await _pinning.UnpinAsync("Archive")).IsNull();
        await Assert.That(await _pinning.PinAsync("Missing")).IsNull();
        await Assert.That(await ReadAsync("Archive")).IsEqualTo(archive);
        await Assert.That(FileSystem.File.GetLastWriteTimeUtc(StateFile)).IsEqualTo(before.AddDays(-1));
    }

    [Test]
    public async Task AnUpdateThatLandsWhilePinning_IsKept()
    {
        var entry = Entry(Source with { Pinned = false });
        await StoredAsync(entry);
        var updated = entry with { Source = Source with { Tag = "v1.6.0", Pinned = false } };
        var pinning = new ModPinning(new UpdateDuringRead(_store, () => _store.SetAsync(updated)), NullLogger<ModPinning>.Instance);

        await pinning.PinAsync(entry.Folder);

        await Assert.That(await ReadAsync(entry.Folder)).IsEqualTo(updated with { Source = Source with { Tag = "v1.6.0", Pinned = true } });
    }

    /// <summary>
    /// Lets another write of state.json land once a caller has read the entries: right after a plain read, or, where
    /// the read and the write share the store's lock, just before it, the only place it can land then.
    /// </summary>
    private sealed class UpdateDuringRead : IModStateStore
    {
        private readonly IModStateStore _inner;
        private readonly Func<Task> _otherUpdate;

        public UpdateDuringRead(IModStateStore inner, Func<Task> otherUpdate)
        {
            _inner = inner;
            _otherUpdate = otherUpdate;
        }

        public async Task<IReadOnlyDictionary<string, ModStateEntry>> LoadAsync(CancellationToken cancellationToken = default)
        {
            var entries = await _inner.LoadAsync(cancellationToken);
            await _otherUpdate();
            return entries;
        }

        public async Task<ModStateEntry?> UpdateAsync(
            string folder,
            Func<ModStateEntry, ModStateEntry?> change,
            CancellationToken cancellationToken = default)
        {
            await _otherUpdate();
            return await _inner.UpdateAsync(folder, change, cancellationToken);
        }

        public Task SetAsync(ModStateEntry entry, CancellationToken cancellationToken = default) =>
            _inner.SetAsync(entry, cancellationToken);

        public Task RemoveAsync(string folder, CancellationToken cancellationToken = default) =>
            _inner.RemoveAsync(folder, cancellationToken);
    }
}