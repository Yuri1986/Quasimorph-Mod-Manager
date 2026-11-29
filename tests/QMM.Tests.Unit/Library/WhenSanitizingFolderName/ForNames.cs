using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenSanitizingFolderName;

public class ForNames
{
    private readonly FolderNameSanitizer _sanitizer = new();

    [Test]
    [Arguments("Double Backpack Size", "Double Backpack Size")]
    [Arguments("Mod: Extra", "Mod Extra")]
    [Arguments("A/B\\C", "A B C")]
    [Arguments("<What?> *Now* |pipe| \"quoted\"", "What Now pipe quoted")]
    [Arguments("Tab\tand\nnewline", "Tab and newline")]
    [Arguments("Trailing dots...", "Trailing dots")]
    [Arguments("Trailing spaces . . ", "Trailing spaces")]
    [Arguments("   Leading spaces", "Leading spaces")]
    [Arguments("Upgrade — Extended", "Upgrade — Extended")]
    [Arguments("Żółć 日本語 🎒", "Żółć 日本語 🎒")]
    [Arguments("v1.2 Release", "v1.2 Release")]
    [Arguments("CON", "CON_")]
    [Arguments("nul.txt", "nul_.txt")]
    [Arguments("COM1", "COM1_")]
    [Arguments("CONSOLE", "CONSOLE")]
    [Arguments("???", "")]
    [Arguments("", "")]
    public async Task InvalidPartsAreReplaced(string name, string expected)
    {
        await Assert.That(_sanitizer.Sanitize(name)).IsEqualTo(expected);
    }
}