using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Storage.Models;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Storage.WhenCopyingFolder;

public class ForFolderCopier
{
    private readonly FakeFileSystem _fileSystem = new();

    private string Root => _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-copy");

    private string Source => _fileSystem.Path.Combine(Root, "source");

    private string Destination => _fileSystem.Path.Combine(Root, "destination");

    private FolderCopier Copier => new(_fileSystem, new LimitedStreamCopier(_fileSystem), NullLogger<FolderCopier>.Instance);

    private void WriteSource()
    {
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.Combine(Source, "data", "empty"));
        _fileSystem.File.WriteAllText(_fileSystem.Path.Combine(Source, "modmanifest.json"), "{}");
        _fileSystem.File.WriteAllText(_fileSystem.Path.Combine(Source, "data", "items.txt"), "items");
    }

    private static FolderCopyBudget Budget(int maxEntries, long maxBytes) => new(
        maxEntries,
        () => new InvalidOperationException("too many"),
        new ByteBudget(maxBytes, () => new InvalidOperationException("too big")));

    [Test]
    public async Task EveryFileAndFolder_IsCopied()
    {
        WriteSource();

        await Copier.CopyAsync(Source, Destination);

        await Assert.That(_fileSystem.File.ReadAllText(_fileSystem.Path.Combine(Destination, "modmanifest.json"))).IsEqualTo("{}");
        await Assert.That(_fileSystem.File.ReadAllText(_fileSystem.Path.Combine(Destination, "data", "items.txt"))).IsEqualTo("items");
        await Assert.That(_fileSystem.Directory.Exists(_fileSystem.Path.Combine(Destination, "data", "empty"))).IsTrue();
        await Assert.That(_fileSystem.File.Exists(_fileSystem.Path.Combine(Source, "data", "items.txt"))).IsTrue();
    }

    [Test]
    public async Task WithABudget_EveryEntryAndByteIsCounted()
    {
        WriteSource();
        var budget = Budget(10, 1000);

        await Copier.CopyAsync(Source, Destination, new FolderCopyOptions(Budget: budget));

        await Assert.That(budget.Bytes.Spent).IsEqualTo("{}".Length + "items".Length);
        await Assert.That(_fileSystem.File.ReadAllText(_fileSystem.Path.Combine(Destination, "data", "items.txt"))).IsEqualTo("items");
    }

    [Test]
    public async Task MoreEntriesThanTheBudget_StopTheCopy()
    {
        // modmanifest.json, data, empty, items.txt: four entries.
        WriteSource();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Copier.CopyAsync(Source, Destination, new FolderCopyOptions(Budget: Budget(3, 1000))));

        await Assert.That(exception!.Message).IsEqualTo("too many");
    }

    [Test]
    public async Task MoreBytesThanTheBudget_StopTheCopy()
    {
        WriteSource();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Copier.CopyAsync(Source, Destination, new FolderCopyOptions(Budget: Budget(10, 3))));

        await Assert.That(exception!.Message).IsEqualTo("too big");
    }

    [Test]
    public async Task ACancelledCopy_Throws()
    {
        WriteSource();
        using var cancellation = new CancellationTokenSource();
        _fileSystem.BeforeCopy = (_, _) => cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            Copier.CopyAsync(Source, Destination, cancellationToken: cancellation.Token));

        await Assert.That(_fileSystem.File.Exists(_fileSystem.Path.Combine(Destination, "data", "items.txt"))).IsFalse();
    }

    [Test]
    public async Task TheCopy_RunsOffTheCallersThread()
    {
        WriteSource();
        using var gate = new ManualResetEventSlim();
        _fileSystem.BeforeCopy = (_, _) => gate.Wait(TimeSpan.FromSeconds(10));

        var copy = Copier.CopyAsync(Source, Destination);
        var returnedBeforeTheCopyFinished = !copy.IsCompleted;
        gate.Set();
        await copy;

        await Assert.That(returnedBeforeTheCopyFinished).IsTrue();
    }
}