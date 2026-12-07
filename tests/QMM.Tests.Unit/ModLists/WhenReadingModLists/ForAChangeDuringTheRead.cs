using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.ModLists.Services;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.Tests.Unit.ModLists.WhenReadingModLists;

/// <summary>
/// A change made while the startup read of <c>modlists.json</c> runs waits for that read instead of starting a second
/// one, whose result would replace the lists and the problem note.
/// </summary>
public class ForAChangeDuringTheRead
{
    private const string CorruptProblem = "The mod lists couldn't be read and start empty.";

    private readonly IModListStore _store = Substitute.For<IModListStore>();
    private readonly TaskCompletionSource<ModListsLoadResult> _firstRead = new();

    public ForAChangeDuringTheRead()
    {
        // The first read waits for the test; any later read sees the file the first one moved aside as missing.
        _store.LoadAsync(Arg.Any<CancellationToken>()).Returns(
            _firstRead.Task,
            Task.FromResult(new ModListsLoadResult(ModListsDocument.Empty, ModListsLoadStatus.Missing, null)));
    }

    [Test]
    public async Task TheFileIsReadOnce_AndTheProblemOfThatReadIsKept()
    {
        using var session = new ModListSession(_store, NullLogger<ModListSession>.Instance);

        var startupRead = session.LoadAsync();
        var put = session.PutAsync(new ModList("Default", []), makeCurrent: true);
        _firstRead.SetResult(new ModListsLoadResult(ModListsDocument.Empty, ModListsLoadStatus.Corrupt, CorruptProblem));
        await Task.WhenAll(startupRead, put);

        await _store.Received(1).LoadAsync(Arg.Any<CancellationToken>());
        await Assert.That(session.Problem).IsEqualTo(CorruptProblem);
        await Assert.That(session.Current).IsEqualTo("Default");
    }

    [Test]
    public async Task AChangeMadeWhileWaiting_IsKept_WithTheListsOfTheFile()
    {
        using var session = new ModListSession(_store, NullLogger<ModListSession>.Instance);

        var startupRead = session.LoadAsync();
        var put = session.PutAsync(new ModList("Default", []), makeCurrent: true);
        _firstRead.SetResult(new ModListsLoadResult(new ModListsDocument("Saved", [new ModList("Saved", [])]), ModListsLoadStatus.Loaded, null));
        await Task.WhenAll(startupRead, put);

        await Assert.That(session.Lists.Select(list => list.Name)).IsEquivalentTo(["Saved", "Default"]);
        await Assert.That(session.Current).IsEqualTo("Default");
    }

    [Test]
    public async Task AFirstCallerThatStopsWaiting_DoesntCancelTheReadTheOthersWaitFor()
    {
        using var session = new ModListSession(_store, NullLogger<ModListSession>.Instance);
        using var cancellation = new CancellationTokenSource();

        var cancelledRead = session.LoadAsync(cancellation.Token);
        var put = session.PutAsync(new ModList("Default", []), makeCurrent: true);
        await cancellation.CancelAsync();
        await Assert.That(() => cancelledRead).Throws<OperationCanceledException>();
        _firstRead.SetResult(new ModListsLoadResult(new ModListsDocument("Saved", [new ModList("Saved", [])]), ModListsLoadStatus.Loaded, null));
        await put;

        await _store.Received(1).LoadAsync(Arg.Any<CancellationToken>());
        await _store.DidNotReceive().LoadAsync(cancellation.Token);
        await Assert.That(session.Lists.Select(list => list.Name)).IsEquivalentTo(["Saved", "Default"]);
    }

    [Test]
    public async Task AFailedReadThatNobodyAwaited_IsStartedAgainByTheNextCall()
    {
        using var session = new ModListSession(_store, NullLogger<ModListSession>.Instance);
        using var cancellation = new CancellationTokenSource();

        var cancelledRead = session.LoadAsync(cancellation.Token);
        await cancellation.CancelAsync();
        await Assert.That(() => cancelledRead).Throws<OperationCanceledException>();
        _firstRead.SetException(new IOException("locked"));
        await session.LoadAsync();

        await _store.Received(2).LoadAsync(Arg.Any<CancellationToken>());
        await Assert.That(session.Problem).IsNull();
    }

    [Test]
    public async Task AFailedRead_IsStartedAgainByTheNextCall()
    {
        using var session = new ModListSession(_store, NullLogger<ModListSession>.Instance);

        var startupRead = session.LoadAsync();
        _firstRead.SetException(new IOException("locked"));
        await Assert.That(() => startupRead).Throws<IOException>();
        await session.LoadAsync();

        await _store.Received(2).LoadAsync(Arg.Any<CancellationToken>());
        await Assert.That(session.Problem).IsNull();
    }
}