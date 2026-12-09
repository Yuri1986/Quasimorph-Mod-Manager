using Microsoft.Extensions.Time.Testing;

using QMM.App.Threading.Services;

namespace QMM.Tests.Unit.Threading.WhenAddingElapsedTime;

public class ShouldShowHowLongTheWorkRuns
{
    private readonly FakeTimeProvider _time = new();
    private readonly List<string> _shown = [];

    private ElapsedProgress Start() => new ElapsedProgressFactory(_time).Start(new SynchronousProgress(_shown.Add));

    [Test]
    public async Task EachStep_CarriesTheTimeSinceTheStart()
    {
        using var progress = Start();
        progress.Report("Starting SteamCMD");
        _time.Advance(TimeSpan.FromSeconds(42));

        progress.Report("SteamCMD is connecting to Steam");

        await Assert.That(_shown[0]).IsEqualTo("Starting SteamCMD · 0:00");
        await Assert.That(_shown[^1]).IsEqualTo("SteamCMD is connecting to Steam · 0:42");
    }

    [Test]
    public async Task TheLastStep_IsShownAgainEverySecond_WithTheTimeCounting()
    {
        using var progress = Start();
        progress.Report("Starting SteamCMD");

        _time.Advance(TimeSpan.FromSeconds(1));
        _time.Advance(TimeSpan.FromSeconds(1));

        await Assert.That(_shown).IsEquivalentTo(
            ["Starting SteamCMD · 0:00", "Starting SteamCMD · 0:01", "Starting SteamCMD · 0:02"],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);

        _time.Advance(TimeSpan.FromSeconds(72));
        _time.Advance(TimeSpan.FromSeconds(1));

        await Assert.That(_shown[^1]).IsEqualTo("Starting SteamCMD · 1:15");
    }

    [Test]
    public async Task NothingIsShown_BeforeTheFirstStep()
    {
        using var progress = Start();

        _time.Advance(TimeSpan.FromSeconds(5));

        await Assert.That(_shown).IsEmpty();
    }

    [Test]
    public async Task AnEmptyStep_IsPassedOnWithoutATime_AndStopsTheRepeats()
    {
        using var progress = Start();
        progress.Report("Checking for updates");

        progress.Report(string.Empty);
        _time.Advance(TimeSpan.FromSeconds(5));

        await Assert.That(_shown).IsEquivalentTo(["Checking for updates · 0:00", string.Empty], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task NothingIsShown_AfterDispose()
    {
        var progress = Start();
        progress.Report("Starting SteamCMD");

        progress.Dispose();
        progress.Report("SteamCMD is connecting to Steam");
        _time.Advance(TimeSpan.FromSeconds(5));

        await Assert.That(_shown).IsEquivalentTo(["Starting SteamCMD · 0:00"]);
    }

    private sealed class SynchronousProgress : IProgress<string>
    {
        private readonly Action<string> _report;

        public SynchronousProgress(Action<string> report) => _report = report;

        public void Report(string value) => _report(value);
    }
}