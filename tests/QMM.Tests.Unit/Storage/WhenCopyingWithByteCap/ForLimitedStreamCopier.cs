using QMM.Core.Storage.Models;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Storage.WhenCopyingWithByteCap;

public class ForLimitedStreamCopier
{
    private readonly FakeFileSystem _fileSystem = new();

    private LimitedStreamCopier Copier => new(_fileSystem);

    [Test]
    public async Task TheWholeStream_IsCopied_AndCounted()
    {
        var content = new byte[200_000];
        Random.Shared.NextBytes(content);
        var budget = new ByteBudget(content.Length, () => new InvalidOperationException("too big"));
        using var output = new MemoryStream();

        await Copier.CopyAsync(new MemoryStream(content), output, budget, null, CancellationToken.None);

        await Assert.That(output.ToArray().SequenceEqual(content)).IsTrue();
        await Assert.That(budget.Spent).IsEqualTo(content.Length);
    }

    [Test]
    public async Task Progress_ReportsTheBytesCopiedSoFar()
    {
        var reports = new List<long>();
        using var output = new MemoryStream();

        await Copier.CopyAsync(
            new MemoryStream(new byte[100_000]),
            output,
            new ByteBudget(long.MaxValue, () => new InvalidOperationException()),
            reports.Add,
            CancellationToken.None);

        await Assert.That(reports.Count).IsGreaterThan(0);
        await Assert.That(reports[^1]).IsEqualTo(100_000);
        await Assert.That(reports).IsInOrder();
    }

    [Test]
    public async Task GoingOverTheCap_ThrowsTheCallersException_BeforeWriting()
    {
        var budget = new ByteBudget(10, () => new InvalidOperationException("x is too big"));
        using var output = new MemoryStream();

        await Assert.That(() => Copier.CopyAsync(new MemoryStream(new byte[11]), output, budget, null, CancellationToken.None))
            .Throws<InvalidOperationException>()
            .WithMessage("x is too big");
        await Assert.That(output.Length).IsEqualTo(0);
    }

    [Test]
    public async Task OneBudget_CountsAcrossFiles()
    {
        var folder = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm-copy");
        _fileSystem.Directory.CreateDirectory(folder);
        var budget = new ByteBudget(15, () => new InvalidOperationException("over"));

        await Copier.CopyToFileAsync(new MemoryStream(new byte[10]), _fileSystem.Path.Combine(folder, "a"), budget, null, CancellationToken.None);

        await Assert.That(_fileSystem.File.ReadAllBytes(_fileSystem.Path.Combine(folder, "a")).Length).IsEqualTo(10);
        await Assert.That(() => Copier.CopyToFileAsync(
                new MemoryStream(new byte[10]), _fileSystem.Path.Combine(folder, "b"), budget, null, CancellationToken.None))
            .Throws<InvalidOperationException>()
            .WithMessage("over");
    }
}