using QMM.Core.SteamCmd.Models;
using QMM.Core.SteamCmd.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenParsingSteamCmdOutput;

public sealed class ForRecordedLines
{
    private readonly SteamCmdOutputParser _parser = new();

    [Test]
    public async Task ASuccessLineAfterProgressGivesTheReportedPath()
    {
        var result = _parser.ParseResultLine(
            "Downloading item 3348894966 ...Success. Downloaded item 3348894966 to \"/s/steamapps/workshop/content/2059170/3348894966\" (1542 bytes) ");

        await Assert.That(result).IsNotNull();
        await Assert.That(result!.Id).IsEqualTo(3348894966UL);
        await Assert.That(((SteamCmdItemDownloaded)result).Path).IsEqualTo("/s/steamapps/workshop/content/2059170/3348894966");
        await Assert.That(result.IsSuccess).IsTrue();
    }

    [Test]
    public async Task APathWithSpacesIsKeptWhole()
    {
        var result = _parser.ParseResultLine(@"Success. Downloaded item 42 to ""C:\Program Files\QMM steamcmd\x\42""");

        await Assert.That(((SteamCmdItemDownloaded)result!).Path).IsEqualTo(@"C:\Program Files\QMM steamcmd\x\42");
    }

    [Test]
    public async Task AnErrorLineGivesTheReason()
    {
        var result = (SteamCmdItemFailed)_parser.ParseResultLine("ERROR! Download item 1000000001 failed (File Not Found).")!;

        await Assert.That(result.Id).IsEqualTo(1000000001UL);
        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.Error).IsEqualTo("SteamCMD: download failed (File Not Found)");
        await Assert.That(result.SteamReason).IsEqualTo("File Not Found");
        await Assert.That(result.IsBusy).IsFalse();
    }

    [Test]
    public async Task ABusyLineIsMarkedBusy()
    {
        var result = (SteamCmdItemFailed)_parser.ParseResultLine(
            "Downloading item 3348894966 ...ERROR! Download item 3348894966 failed (Busy).")!;

        await Assert.That(result.IsBusy).IsTrue();
        await Assert.That(result.SteamReason).IsEqualTo("Busy");
        await Assert.That(result.Error).IsEqualTo("SteamCMD: download failed (Busy)");
    }

    [Test]
    public async Task AFailureWhoseTextOnlyLooksBusy_IsNotBusy()
    {
        // Busy is the reason SteamCMD gave, not a match on the error text.
        var result = new SteamCmdItemFailed(42, "SteamCMD: download failed (Busy)");

        await Assert.That(result.IsBusy).IsFalse();
    }

    [Test]
    [Arguments("Steam-API wird geladen...OK")]
    [Arguments("ERROR! Timeout downloading item 1000000002")]
    [Arguments("Downloading item 3348894966 ...")]
    [Arguments("Erfolg. Element 3348894966 heruntergeladen nach \"/s/x\"")]
    [Arguments("Success. Downloaded item abc to \"/s/x\"")]
    [Arguments("")]
    public async Task OtherLinesAreIgnored(string line)
    {
        await Assert.That(_parser.ParseResultLine(line)).IsNull();
    }
}