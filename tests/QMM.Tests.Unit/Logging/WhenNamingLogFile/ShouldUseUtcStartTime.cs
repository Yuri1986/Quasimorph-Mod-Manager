using QMM.Core.Logging.Services;

namespace QMM.Tests.Unit.Logging.WhenNamingLogFile;

public class ShouldUseUtcStartTime
{
    private readonly LogFileNaming _naming = new();

    [Test]
    public async Task ForUtcStart()
    {
        var name = _naming.FileName(new DateTimeOffset(2026, 11, 29, 16, 30, 5, TimeSpan.Zero));

        await Assert.That(name).IsEqualTo("qmm-20261129T163005Z.log");
    }

    [Test]
    public async Task ForStartWithOffset()
    {
        var name = _naming.FileName(new DateTimeOffset(2026, 11, 29, 0, 30, 5, TimeSpan.FromHours(2)));

        await Assert.That(name).IsEqualTo("qmm-20261128T223005Z.log");
    }
}