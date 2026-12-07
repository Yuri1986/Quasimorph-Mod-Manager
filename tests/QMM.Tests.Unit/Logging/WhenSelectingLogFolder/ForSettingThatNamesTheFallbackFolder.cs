using NSubstitute;

using QMM.Core.Logging.Models;
using QMM.Tests.Common.AppData.Services;

namespace QMM.Tests.Unit.Logging.WhenSelectingLogFolder;

/// <summary>
/// The Log folder setting names <c>&lt;AppData&gt;/logs</c> in another letter case: on an OS that ignores case it is
/// the same folder, so it isn't tried a second time as the fallback.
/// </summary>
public class ForSettingThatNamesTheFallbackFolder : LogTargetTestBase
{
    [Test]
    public async Task OnACaseInsensitiveOs_TheFolderIsTriedOnce()
    {
        Location = new FixedAppDataLocation(Path.GetTempPath()) { PathComparison = StringComparison.OrdinalIgnoreCase };
        Probe.CanWrite(Arg.Any<string>()).Returns(false);
        var configured = AppDataLogs.ToUpperInvariant();

        var target = Select(configured);

        await Assert.That(target.Status).IsEqualTo(LogTargetStatus.None);
        Probe.ReceivedWithAnyArgs(1).CanWrite(default!);
    }

    [Test]
    public async Task OnACaseSensitiveOs_TheFallbackIsTriedToo()
    {
        Probe.CanWrite(Arg.Any<string>()).Returns(false);
        var configured = AppDataLogs.ToUpperInvariant();

        Select(configured);

        Probe.ReceivedWithAnyArgs(2).CanWrite(default!);
    }
}