using QMM.Core.Time.Services;

namespace QMM.Tests.Unit.Time.WhenReadingSystemClock;

public class ShouldReturnCurrentUtcTime
{
    [Test]
    public async Task WithNoOffset()
    {
        var before = DateTimeOffset.UtcNow;

        var now = new SystemClock().UtcNow;

        await Assert.That(now.Offset).IsEqualTo(TimeSpan.Zero);
        await Assert.That(now).IsGreaterThanOrEqualTo(before);
        await Assert.That(now).IsLessThanOrEqualTo(DateTimeOffset.UtcNow);
    }
}