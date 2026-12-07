using QMM.App.Threading.Services;

namespace QMM.Tests.Unit.Threading.WhenEnteringAnExclusiveGate;

public sealed class ShouldLetOneRunThrough
{
    private readonly ExclusiveGate _gate = new();

    [Test]
    public async Task AndTurnAwayASecondWhileTheFirstHoldsIt()
    {
        using var first = _gate.TryEnter();
        var second = _gate.TryEnter();

        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNull();
    }

    [Test]
    public async Task AndLetTheNextThroughOnceTheFirstIsDone()
    {
        _gate.TryEnter()!.Dispose();

        using var next = _gate.TryEnter();

        await Assert.That(next).IsNotNull();
    }

    [Test]
    public async Task AndNotFreeALaterRunWhenAnEarlierHandleIsDisposedAgain()
    {
        var first = _gate.TryEnter()!;
        first.Dispose();
        using var later = _gate.TryEnter();

        first.Dispose();

        await Assert.That(_gate.TryEnter()).IsNull();
    }
}