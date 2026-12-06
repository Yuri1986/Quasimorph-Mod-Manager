using NSubstitute;

using QMM.App.ModLists.Services;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.Tests.Unit.ModLists.WhenWritingModLists;

public class ShouldWriteOneAtATime
{
    [Test]
    public async Task ASecondWrite_WaitsForTheFirst_AndKeepsTheOrder()
    {
        var store = Substitute.For<IModListStore>();
        var firstWrite = new TaskCompletionSource();
        var written = new List<string>();
        store.SaveAsync(Arg.Any<ModListsDocument>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var document = call.Arg<ModListsDocument>();
            written.Add(document.Current ?? string.Empty);
            return written.Count == 1 ? firstWrite.Task : Task.CompletedTask;
        });
        using var session = new ModListSession(store);

        var first = session.PutAsync(new ModList("A", []), makeCurrent: true);
        var second = session.PutAsync(new ModList("B", []), makeCurrent: true);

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
        var store = Substitute.For<IModListStore>();
        var calls = 0;
        store.SaveAsync(Arg.Any<ModListsDocument>(), Arg.Any<CancellationToken>()).Returns(_ =>
            ++calls == 1 ? Task.FromException(new IOException("disk full")) : Task.CompletedTask);
        using var session = new ModListSession(store);

        await Assert.That(() => session.PutAsync(new ModList("A", []), makeCurrent: true)).Throws<IOException>();
        await session.PutAsync(new ModList("B", []), makeCurrent: true);

        await Assert.That(calls).IsEqualTo(2);
    }
}