using QMM.Core.GameProcess.Services;

namespace QMM.Tests.Unit.GameProcess.WhenMatchingProcessName;

public class ForGameNames
{
    private static readonly string[] DefaultNames = ["Quasimorph.exe", "Quasimorph"];

    [Test]
    [Arguments("Quasimorph")]
    [Arguments("quasimorph")]
    [Arguments("Quasimorph.exe")]
    [Arguments("QUASIMORPH.EXE")]
    public async Task Matches_IgnoringCaseAndExe(string processName)
    {
        await Assert.That(new GameProcessMatcher().MatchesProcessName(processName, DefaultNames)).IsTrue();
    }

    [Test]
    [Arguments("Quasimorph2")]
    [Arguments("QuasimorphLauncher")]
    [Arguments("wine")]
    [Arguments("")]
    public async Task DoesNotMatch_OtherNames(string processName)
    {
        await Assert.That(new GameProcessMatcher().MatchesProcessName(processName, DefaultNames)).IsFalse();
    }

    [Test]
    public async Task MatchesTheNativeProcess_WhenOnlyTheExeIsConfigured()
    {
        await Assert.That(new GameProcessMatcher().MatchesProcessName("Quasimorph", ["Quasimorph.exe"])).IsTrue();
    }
}