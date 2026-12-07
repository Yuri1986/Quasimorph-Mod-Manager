using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.ModLists.Services;
using QMM.Core.ModLists.Models;
using QMM.Tests.Common.ModLists.Services;

namespace QMM.Tests.Unit.ModLists.WhenReadingModLists;

/// <summary>
/// The session never writes over a <c>modlists.json</c> it couldn't read; a corrupt one was already moved aside.
/// </summary>
public class ForAFileThatCouldntBeUsed
{
    private readonly FakeModListStore _store = new();
    private readonly FakeLogger<ModListSession> _logger = new();

    [Test]
    [Arguments(ModListsLoadStatus.TooNew)]
    [Arguments(ModListsLoadStatus.Unreadable)]
    public async Task Changes_ApplyButAreNotSaved(ModListsLoadStatus status)
    {
        _store.LoadResult = new ModListsLoadResult(ModListsDocument.Empty, status, "The mod lists couldn't be read.");
        using var session = new ModListSession(_store, _logger);

        await session.LoadAsync();
        await session.PutAsync(new ModList("Default", []), makeCurrent: true);
        await session.SetCurrentAsync("Default");

        await Assert.That(session.Problem).IsEqualTo("The mod lists couldn't be read.");
        await Assert.That(session.Current).IsEqualTo("Default");
        await Assert.That(_store.SaveCount).IsEqualTo(0);
    }

    [Test]
    public async Task ASkippedWrite_IsLoggedOnce_AtInformation()
    {
        _store.LoadResult = new ModListsLoadResult(ModListsDocument.Empty, ModListsLoadStatus.Unreadable, "The mod lists couldn't be read.");
        using var session = new ModListSession(_store, _logger);

        await session.PutAsync(new ModList("Default", []), makeCurrent: true);
        await session.PutAsync(new ModList("Minimal", []), makeCurrent: false);
        await session.SetCurrentAsync("Minimal");

        var records = _logger.Collector.GetSnapshot();
        await Assert.That(records.Count).IsEqualTo(1);
        await Assert.That(records[0].Level).IsEqualTo(LogLevel.Information);
    }

    [Test]
    public async Task ACorruptFile_WasMovedAside_SoChangesAreSaved()
    {
        _store.LoadResult = new ModListsLoadResult(ModListsDocument.Empty, ModListsLoadStatus.Corrupt, "The mod lists couldn't be read and start empty.");
        using var session = new ModListSession(_store, _logger);

        await session.LoadAsync();
        await session.PutAsync(new ModList("Default", []), makeCurrent: true);

        await Assert.That(session.Problem).IsEqualTo("The mod lists couldn't be read and start empty.");
        await Assert.That(_store.SaveCount).IsEqualTo(1);
    }

    [Test]
    public async Task AChangeBeforeTheRead_ReadsTheFileFirst_SoItsListsAreKept()
    {
        _store.Document = new ModListsDocument("Minimal", [new ModList("Minimal", [])]);
        using var session = new ModListSession(_store, _logger);

        await session.PutAsync(new ModList("Default", []), makeCurrent: true);

        await Assert.That(_store.Document.Lists.Select(list => list.Name)).IsEquivalentTo(["Minimal", "Default"]);
    }
}