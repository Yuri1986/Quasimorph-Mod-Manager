using QMM.Core.Logging.Services;

namespace QMM.Tests.Unit.Logging.WhenNamingLogFile;

public class ForExistingFileNames
{
    private static readonly DateTimeOffset Start = new(2026, 11, 29, 16, 30, 5, TimeSpan.Zero);
    private readonly LogFileNaming _naming = new();

    [Test]
    [Arguments("qmm-20261129T163005Z.log")]
    [Arguments("qmm-20261129T163005Z_001.log")]
    [Arguments("qmm-20250101T000000Z_1234.log")]
    public async Task LogFiles_AreRecognized(string name) => await Assert.That(_naming.IsLogFile(name)).IsTrue();

    [Test]
    [Arguments("qmm.log")]
    [Arguments("qmm-notes.log")]
    [Arguments("qmm-20261129T163005Z.txt")]
    [Arguments("qmm-20261129T163005Z_01.log")]
    [Arguments("other-20261129T163005Z.log")]
    public async Task OtherFiles_AreNotRecognized(string name) => await Assert.That(_naming.IsLogFile(name)).IsFalse();

    [Test]
    [Arguments("qmm-20261129T163005Z.log")]
    [Arguments("qmm-20261129T163005Z_002.log")]
    public async Task FilesOfTheRun_BelongToIt(string name) =>
        await Assert.That(_naming.BelongsToRun(name, Start)).IsTrue();

    [Test]
    [Arguments("qmm-20261129T163006Z.log")]
    [Arguments("qmm-20261129T163005Z.txt")]
    public async Task FilesOfOtherRuns_DoNotBelongToIt(string name) =>
        await Assert.That(_naming.BelongsToRun(name, Start)).IsFalse();

    [Test]
    public async Task SearchPattern_FindsEveryLogFileName() =>
        await Assert.That(_naming.SearchPattern).IsEqualTo("qmm-*.log");
}