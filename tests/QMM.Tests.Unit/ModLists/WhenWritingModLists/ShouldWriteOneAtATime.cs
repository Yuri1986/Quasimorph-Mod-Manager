using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.ModLists.Services;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.Tests.Unit.ModLists.WhenWritingModLists;

public class ShouldWriteOneAtATime
{
    private static IModListStore Store()
    {
        var store = Substitute.For<IModListStore>();
        store.LoadAsync(Arg.Any<CancellationToken>())
            .Returns(new ModListsLoadResult(
                new ModListsDocument("Default", [new ModList("Default", [])]),
                ModListsLoadStatus.Loaded,
                null));
        return store;
    }

    [Test]
    public async Task ASecondWrite_WaitsForTheFirst_AndKeepsTheOrder()
    {
        var store = Store();
        var firstWrite = new TaskCompletionSource();
        var written = new List<string>();
        store.SaveAsync(Arg.Any<ModListsDocument>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var document = call.Arg<ModListsDocument>();
            written.Add(document.Current ?? string.Empty);
            return written.Count == 1 ? firstWrite.Task : Task.CompletedTask;
        });
        using var session = new ModListSession(store, NullLogger<ModListSession>.Instance);

        var first = session.PutAsCurrentAsync(new ModList("A", []));
        var second = session.PutAsCurrentAsync(new ModList("B", []));

        // The lists apply at once; only the file waits.
        await Assert.That(session.Current).IsEqualTo("B");
        await Assert.That(written).IsEquivalentTo(["A"]);

        firstWrite.SetResult();
        await Task.WhenAll(first, second);

        await Assert.That(written).IsEquivalentTo(["A", "B"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task AFailedWrite_DoesNotBlockTheNextOne()
    {
        var store = Store();
        var calls = 0;
        store.SaveAsync(Arg.Any<ModListsDocument>(), Arg.Any<CancellationToken>()).Returns(_ =>
            ++calls == 1 ? Task.FromException(new IOException("disk full")) : Task.CompletedTask);
        using var session = new ModListSession(store, NullLogger<ModListSession>.Instance);

        await Assert.That(() => session.PutAsCurrentAsync(new ModList("A", []))).Throws<IOException>();
        await session.PutAsCurrentAsync(new ModList("B", []));

        await Assert.That(calls).IsEqualTo(2);
    }
}