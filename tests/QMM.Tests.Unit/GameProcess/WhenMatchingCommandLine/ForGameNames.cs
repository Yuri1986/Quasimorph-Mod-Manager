using QMM.Core.GameProcess.Services;

namespace QMM.Tests.Unit.GameProcess.WhenMatchingCommandLine;

public class ForGameNames
{
    private static readonly string[] DefaultNames = ["Quasimorph.exe", "Quasimorph"];

    [Test]
    [Arguments(@"C:\GOG Games\Quasimorph\Quasimorph.exe")]
    [Arguments("/home/user/Games/Heroic/Quasimorph/Quasimorph.exe -screen-fullscreen 1")]
    [Arguments("wine quasimorph.exe")]
    [Arguments("Quasimorph.exe")]
    public async Task Matches_TheExeAsAWholeFileName(string commandLine)
    {
        await Assert.That(new GameProcessMatcher().MatchesCommandLine(commandLine, DefaultNames)).IsTrue();
    }

    [Test]
    [Arguments("grep Quasimorph")]
    [Arguments("/usr/bin/NotQuasimorph.exe")]
    [Arguments("/games/Quasimorph.exe.bak")]
    [Arguments("/games/Quasimorph.exe_backup/run")]
    [Arguments("")]
    public async Task DoesNotMatch_PartsOfOtherNames_OrNamesWithoutExe(string commandLine)
    {
        await Assert.That(new GameProcessMatcher().MatchesCommandLine(commandLine, DefaultNames)).IsFalse();
    }

    [Test]
    public async Task DoesNotSearch_NamesWithoutExe()
    {
        await Assert.That(new GameProcessMatcher().MatchesCommandLine("/opt/Quasimorph", ["Quasimorph"])).IsFalse();
    }
}