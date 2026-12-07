using Microsoft.Extensions.Time.Testing;

using QMM.App.Library.Services;
using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;

namespace QMM.Tests.Unit.Library.WhenFormattingModText;

public class ForLocalTimes
{
    private static readonly DateTimeOffset Utc = new(2026, 11, 29, 23, 30, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new();
    private readonly LocalTimeFormatter _formatter;
    private readonly ModStateFormatter _states;

    public ForLocalTimes()
    {
        _formatter = new LocalTimeFormatter(_time);
        _states = new ModStateFormatter(_formatter);
    }

    [Test]
    public async Task UsesTheTimeProvidersZone_NotTheMachines()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("QMM+2", TimeSpan.FromHours(2), "QMM+2", "QMM+2"));

        await Assert.That(_formatter.FormatLocalTime(Utc)).IsEqualTo("2026-11-30 01:30");
    }

    [Test]
    public async Task KeepsTheTimeInUtc_WhenTheZoneIsUtc()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.Utc);

        await Assert.That(_formatter.FormatLocalTime(Utc.ToOffset(TimeSpan.FromHours(-5)))).IsEqualTo("2026-11-29 23:30");
    }

    [Test]
    public async Task ALoadFailureUsesTheSameTime()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("QMM-3", TimeSpan.FromHours(-3), "QMM-3", "QMM-3"));

        var text = _states.FormatLoadFailure(new ModLoadFailure("MCM", "broken"), Utc);

        await Assert.That(text).IsEqualTo("Failed to load at the last game start (2026-11-29 20:30): broken");
    }

    [Test]
    public async Task AProblemWithoutATimeSaysSo()
    {
        var text = _states.FormatProblem(new ModProblem(ModProblemKind.LoadFailed, ["MCM"], Detail: "broken"));

        await Assert.That(text).IsEqualTo("\"MCM\" failed to load at the last game start (unknown time): broken");
    }
}