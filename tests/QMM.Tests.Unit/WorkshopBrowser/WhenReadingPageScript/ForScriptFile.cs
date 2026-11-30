using System.IO.Abstractions.TestingHelpers;

using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenReadingPageScript;

/// <summary>
/// Spec "In-page badges": <c>Assets/workshop.js</c> is an editable file; spec test 13: a missing file leaves the
/// browser working.
/// </summary>
public class ForScriptFile
{
    private readonly MockFileSystem _fileSystem = new();

    private string ScriptPath => _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm", "Assets", "workshop.js");

    [Test]
    public async Task AnExistingFile_IsRead_EachTime()
    {
        _fileSystem.AddFile(ScriptPath, new MockFileData("first();"));
        var source = new FileWorkshopScriptSource(_fileSystem, new WorkshopScriptLocation(ScriptPath));

        var first = await source.ReadAsync();
        _fileSystem.File.WriteAllText(ScriptPath, "edited();");
        var second = await source.ReadAsync();

        await Assert.That(first).IsEqualTo("first();");
        await Assert.That(second).IsEqualTo("edited();");
    }

    [Test]
    public async Task AMissingFile_GivesNoScript()
    {
        var source = new FileWorkshopScriptSource(_fileSystem, new WorkshopScriptLocation(ScriptPath));

        await Assert.That(await source.ReadAsync()).IsNull();
    }

    [Test]
    public async Task AnEmptyFile_GivesNoScript()
    {
        _fileSystem.AddFile(ScriptPath, new MockFileData("  \n"));
        var source = new FileWorkshopScriptSource(_fileSystem, new WorkshopScriptLocation(ScriptPath));

        await Assert.That(await source.ReadAsync()).IsNull();
    }
}