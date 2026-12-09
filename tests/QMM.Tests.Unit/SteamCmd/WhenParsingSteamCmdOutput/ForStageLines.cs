using QMM.Core.SteamCmd.Models;
using QMM.Core.SteamCmd.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenParsingSteamCmdOutput;

/// <summary>
/// The lines that show how far a run has got, as SteamCMD 1794537082 printed them on a Polish Windows (2026-12-09).
/// </summary>
public sealed class ForStageLines
{
    private readonly SteamCmdOutputParser _parser = new();

    [Test]
    [Arguments("Connecting anonymously to Steam Public...Retrying... ")]
    [Arguments("Logging in user 'anonymous' to Steam Public...OK")]
    [Arguments("Waiting for client config...OK")]
    [Arguments("Waiting for user info...OK")]
    public async Task TheLoginLines_AreConnecting(string line)
    {
        await Assert.That(_parser.ParseStageLine(line)).IsEqualTo(new SteamCmdStageLine(SteamCmdStage.Connecting));
    }

    [Test]
    public async Task ADownloadingLine_NamesTheItem_AlsoWithItsResultOnTheSameLine()
    {
        await Assert.That(_parser.ParseStageLine("Downloading item 3836086814 ..."))
            .IsEqualTo(new SteamCmdStageLine(SteamCmdStage.Downloading, 3836086814));
        await Assert.That(_parser.ParseStageLine("Downloading item 42 ...Success. Downloaded item 42 to \"x\" (10 bytes)"))
            .IsEqualTo(new SteamCmdStageLine(SteamCmdStage.Downloading, 42));
    }

    [Test]
    [Arguments("[  0%] Wyszukiwanie dostępnych aktualizacji…", 0)]
    [Arguments("[ 45%] Downloading update (12,345 of 50,000 KB)...", 45)]
    [Arguments("[100%] Download Complete.", 100)]
    public async Task TheSelfUpdateLines_InAnyLanguage_AreUpdatingWithTheirPercent(string line, int percent)
    {
        await Assert.That(_parser.ParseStageLine(line)).IsEqualTo(new SteamCmdStageLine(SteamCmdStage.Updating, Percent: percent));
    }

    [Test]
    public async Task ASelfUpdateLineWithoutAPercent_IsUpdating()
    {
        await Assert.That(_parser.ParseStageLine("[----] Weryfikowanie instalacji…"))
            .IsEqualTo(new SteamCmdStageLine(SteamCmdStage.Updating));
    }

    [Test]
    [Arguments("Steam Console Client (c) Valve Corporation - version 1794537082")]
    [Arguments("-- type 'quit' to exit --")]
    [Arguments("Loading Steam API...OK")]
    [Arguments("")]
    [Arguments("Success. Downloaded item 42 to \"x\" (10 bytes)")]
    [Arguments("A mod title with [ 45%] in it")]
    public async Task AnyOtherLine_IsNoStage(string line)
    {
        await Assert.That(_parser.ParseStageLine(line)).IsNull();
    }
}