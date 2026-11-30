using System.IO.Abstractions.TestingHelpers;

using Microsoft.Extensions.Logging;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenReadingPageScript;

/// <summary>
/// Spec "In-page badges": <c>Assets/workshop.js</c> is an editable file; spec test 13: a missing file leaves the
/// browser working.
/// </summary>
public class ForScriptFile : ScriptSourceTestBase
{
    [Test]
    public async Task AnExistingFile_IsRead_EachTime()
    {
        FileSystem.AddFile(BundledPath, new MockFileData("first();"));

        var first = await Source.ReadAsync();
        FileSystem.File.WriteAllText(BundledPath, "edited();");
        var second = await Source.ReadAsync();

        await Assert.That(first).IsEqualTo("first();");
        await Assert.That(second).IsEqualTo("edited();");
    }

    [Test]
    public async Task TheUsedFile_IsLoggedOnce()
    {
        FileSystem.AddFile(BundledPath, new MockFileData("// qmm-workshop-script: 4\nrun();"));

        await Source.ReadAsync();
        await Source.ReadAsync();

        var records = Records(LogLevel.Information);
        await Assert.That(records.Count).IsEqualTo(1);
        await Assert.That(records[0].Message).Contains(BundledPath).And.Contains("version 4");
    }

    [Test]
    public async Task AMissingFile_GivesNoScript()
    {
        await Assert.That(await Source.ReadAsync()).IsNull();
    }

    [Test]
    public async Task AnEmptyFile_GivesNoScript()
    {
        FileSystem.AddFile(BundledPath, new MockFileData("  \n"));

        await Assert.That(await Source.ReadAsync()).IsNull();
    }
}