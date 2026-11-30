using System.IO.Abstractions.TestingHelpers;

using Microsoft.Extensions.Logging;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenReadingPageScript;

/// <summary>
/// Spec "In-page badges" (issue 21): <c>&lt;AppData&gt;/workshop.js</c> replaces the bundled script only when its version
/// line is higher; otherwise it is ignored with a warning, so a stale copy never masks a fix shipped in a release.
/// </summary>
public class ForAppDataCopy : ScriptSourceTestBase
{
    private const string BundledV3 = "// qmm-workshop-script: 3\nbundled();";

    [Test]
    public async Task AHigherVersion_IsUsed_AndLogged()
    {
        FileSystem.AddFile(BundledPath, new MockFileData(BundledV3));
        FileSystem.AddFile(CopyPath, new MockFileData("// qmm-workshop-script: 4\ncopy();"));

        var script = await Source.ReadAsync();

        await Assert.That(script).IsEqualTo("// qmm-workshop-script: 4\ncopy();");
        var records = Records(LogLevel.Information);
        await Assert.That(records.Count).IsEqualTo(1);
        await Assert.That(records[0].Message).Contains(CopyPath).And.Contains("version 4");
        await Assert.That(Records(LogLevel.Warning)).IsEmpty();
    }

    [Test]
    [Arguments("// qmm-workshop-script: 3\ncopy();")]
    [Arguments("// qmm-workshop-script: 2\ncopy();")]
    public async Task AnEqualOrLowerVersion_IsIgnored_WithOneWarning(string copy)
    {
        FileSystem.AddFile(BundledPath, new MockFileData(BundledV3));
        FileSystem.AddFile(CopyPath, new MockFileData(copy));

        var first = await Source.ReadAsync();
        var second = await Source.ReadAsync();

        await Assert.That(first).IsEqualTo(BundledV3);
        await Assert.That(second).IsEqualTo(BundledV3);
        var warnings = Records(LogLevel.Warning);
        await Assert.That(warnings.Count).IsEqualTo(1);
        await Assert.That(warnings[0].Message).Contains(CopyPath).And.Contains("isn't newer");
    }

    [Test]
    public async Task ACopyWithoutAVersion_IsIgnored_WithOneWarning()
    {
        FileSystem.AddFile(BundledPath, new MockFileData(BundledV3));
        FileSystem.AddFile(CopyPath, new MockFileData("copy();"));

        await Source.ReadAsync();
        var script = await Source.ReadAsync();

        await Assert.That(script).IsEqualTo(BundledV3);
        var warnings = Records(LogLevel.Warning);
        await Assert.That(warnings.Count).IsEqualTo(1);
        await Assert.That(warnings[0].Message).Contains(CopyPath).And.Contains("qmm-workshop-script");
    }

    [Test]
    public async Task AVersionedCopy_BeatsABundledScriptWithoutAVersion()
    {
        FileSystem.AddFile(BundledPath, new MockFileData("bundled();"));
        FileSystem.AddFile(CopyPath, new MockFileData("// qmm-workshop-script: 0\ncopy();"));

        await Assert.That(await Source.ReadAsync()).IsEqualTo("// qmm-workshop-script: 0\ncopy();");
    }

    [Test]
    public async Task AVersionedCopy_IsUsed_WhenTheBundledScriptIsMissing()
    {
        FileSystem.AddFile(CopyPath, new MockFileData("// qmm-workshop-script: 1\ncopy();"));

        await Assert.That(await Source.ReadAsync()).IsEqualTo("// qmm-workshop-script: 1\ncopy();");
    }

    [Test]
    public async Task ACopyEditedToAHigherVersion_TakesOver_OnTheNextRead()
    {
        FileSystem.AddFile(BundledPath, new MockFileData(BundledV3));
        FileSystem.AddFile(CopyPath, new MockFileData("// qmm-workshop-script: 3\ncopy();"));

        var before = await Source.ReadAsync();
        FileSystem.File.WriteAllText(CopyPath, "// qmm-workshop-script: 5\ncopy();");
        var after = await Source.ReadAsync();

        await Assert.That(before).IsEqualTo(BundledV3);
        await Assert.That(after).IsEqualTo("// qmm-workshop-script: 5\ncopy();");
        await Assert.That(Records(LogLevel.Warning).Count).IsEqualTo(1);
        await Assert.That(Records(LogLevel.Information).Count).IsEqualTo(1);
    }

    [Test]
    public async Task AnEmptyCopy_IsTreatedAsMissing()
    {
        FileSystem.AddFile(BundledPath, new MockFileData(BundledV3));
        FileSystem.AddFile(CopyPath, new MockFileData(" \n"));

        await Assert.That(await Source.ReadAsync()).IsEqualTo(BundledV3);
        await Assert.That(Records(LogLevel.Warning)).IsEmpty();
    }
}