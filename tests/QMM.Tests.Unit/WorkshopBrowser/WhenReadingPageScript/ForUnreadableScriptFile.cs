using System.IO.Abstractions.TestingHelpers;

using Microsoft.Extensions.Logging;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenReadingPageScript;

/// <summary>
/// A script file that exists but can't be read gives no script, with one warning per file until it reads again.
/// </summary>
public class ForUnreadableScriptFile : ScriptSourceTestBase
{
    private void AddLockedFile(string path) =>
        FileSystem.AddFile(path, new MockFileData("run();") { AllowedFileShare = FileShare.None });

    [Test]
    public async Task ALockedBundledFile_GivesNoScript_WithOneWarning()
    {
        AddLockedFile(BundledPath);

        var first = await Source.ReadAsync();
        await Source.ReadAsync();

        await Assert.That(first).IsNull();
        var warnings = Records(LogLevel.Warning);
        await Assert.That(warnings.Count).IsEqualTo(1);
        await Assert.That(warnings[0].Message).Contains(BundledPath);
        await Assert.That(warnings[0].Exception).IsNotNull();
    }

    [Test]
    public async Task ALockedCopy_IsWarnedAbout_AndTheBundledScriptIsUsed()
    {
        FileSystem.AddFile(BundledPath, new MockFileData("// qmm-workshop-script: 4\nrun();"));
        AddLockedFile(CopyPath);

        var script = await Source.ReadAsync();
        await Source.ReadAsync();

        await Assert.That(script).IsEqualTo("// qmm-workshop-script: 4\nrun();");
        var warnings = Records(LogLevel.Warning);
        await Assert.That(warnings.Count).IsEqualTo(1);
        await Assert.That(warnings[0].Message).Contains(CopyPath);
    }

    [Test]
    public async Task AFileThatReadsAgainAndFailsAgain_IsWarnedAboutAgain()
    {
        AddLockedFile(BundledPath);
        await Source.ReadAsync();
        FileSystem.GetFile(BundledPath).AllowedFileShare = FileShare.Read;
        await Source.ReadAsync();
        FileSystem.GetFile(BundledPath).AllowedFileShare = FileShare.None;

        await Source.ReadAsync();

        await Assert.That(Records(LogLevel.Warning).Count).IsEqualTo(2);
    }
}