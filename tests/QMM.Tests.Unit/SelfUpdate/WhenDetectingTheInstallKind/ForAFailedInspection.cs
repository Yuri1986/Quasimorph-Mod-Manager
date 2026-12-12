using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.App.SelfUpdate.Abstractions;
using QMM.App.SelfUpdate.Services;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.SelfUpdate.WhenDetectingTheInstallKind;

/// <summary>
/// A failure to ask Velopack about the running copy makes it a manual copy, and is logged at Warning so it shows at the
/// default level (review PA-D5).
/// </summary>
public class ForAFailedInspection
{
    [Test]
    public async Task TheCopyCountsAsManual_AndAWarningIsLogged()
    {
        var sources = Substitute.For<IVelopackUpdateSourceFactory>();
        sources.Create(Arg.Any<QmmUpdateChannel>()).Throws(new InvalidOperationException("no source"));
        var logger = new FakeLogger<VelopackUpdateManager>();

        var manager = new VelopackUpdateManager(sources, logger);

        await Assert.That(manager.IsInstalled).IsFalse();
        var warning = logger.Collector.GetSnapshot().Single(entry => entry.Level == LogLevel.Warning);
        await Assert.That(warning.Exception).IsTypeOf<InvalidOperationException>();
    }
}