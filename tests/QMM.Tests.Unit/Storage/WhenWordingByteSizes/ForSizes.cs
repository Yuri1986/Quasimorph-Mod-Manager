using QMM.Core.Archives.Models;
using QMM.Core.Storage.Models;

namespace QMM.Tests.Unit.Storage.WhenWordingByteSizes;

public class ForSizes
{
    [Test]
    [Arguments(2L * 1024 * 1024 * 1024, "2 GB")]
    [Arguments(3L * 1024 * 1024, "3 MB")]
    [Arguments(1536L * 1024 * 1024, "1536 MB")]
    [Arguments(1500L, "1,500 bytes")]
    [Arguments(1024L, "1,024 bytes")]
    public async Task AnExactSize_IsWholeGigabytesOrMegabytes_ElseBytes(long bytes, string expected)
    {
        await Assert.That(new ByteSize(bytes).ToExactText()).IsEqualTo(expected);
    }

    [Test]
    [Arguments(1L, "1 KB")]
    [Arguments(1025L, "2 KB")]
    [Arguments(1024L * 1024 - 1, "1024 KB")]
    [Arguments(1024L * 1024, "1.0 MB")]
    [Arguments(1288490L, "1.2 MB")]
    public async Task AnApproximateSize_IsKilobytesRoundedUp_OrMegabytesWithOneDecimal(long bytes, string expected)
    {
        await Assert.That(new ByteSize(bytes).ToApproximateText()).IsEqualTo(expected);
    }

    [Test]
    [Arguments(1L, 1024L, true)]
    [Arguments(1024L, 1025L, false)]
    [Arguments(1024L * 1024 - 1, 1024L * 1024, false)]
    [Arguments(1024L * 1024, 1024L * 1024 + 52428, true)]
    [Arguments(1024L * 1024, 1024L * 1024 + 52429, false)]
    [Arguments(1310720L, 1310719L, false)]
    public async Task TwoSizes_HaveTheSameApproximateText_ExactlyWhenTheyAreWordedAlike(long first, long second, bool expected)
    {
        var a = new ByteSize(first);
        var b = new ByteSize(second);

        await Assert.That(a.HasSameApproximateText(b)).IsEqualTo(expected);
        await Assert.That(a.ToApproximateText() == b.ToApproximateText()).IsEqualTo(expected);
    }

    [Test]
    [Arguments(1310720L, "1.3 MB")]
    [Arguments(1310719L, "1.2 MB")]
    [Arguments(1153433L, "1.1 MB")]
    public async Task MegabytesAreRoundedHalfAwayFromZero(long bytes, string expected)
    {
        await Assert.That(new ByteSize(bytes).ToApproximateText()).IsEqualTo(expected);
    }

    [Test]
    public async Task APartOfASize_IsInTheSizesUnit()
    {
        await Assert.That(new ByteSize(3L * 1024 * 1024).ToApproximateTextOf(new ByteSize(1288490))).IsEqualTo("1.2 of 3.0 MB");
        await Assert.That(new ByteSize(120L * 1024).ToApproximateTextOf(new ByteSize(40L * 1024))).IsEqualTo("40 of 120 KB");
    }

    [Test]
    public async Task TheArchiveLimit_IsWordedExactly()
    {
        await Assert.That(ArchiveLimits.Default.MaxTotalSizeText).IsEqualTo("2 GB");
    }
}