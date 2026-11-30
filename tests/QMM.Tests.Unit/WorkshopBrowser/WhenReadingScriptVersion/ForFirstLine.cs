using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenReadingScriptVersion;

/// <summary>
/// Spec "In-page badges": a script declares its version on its first line, <c>// qmm-workshop-script: N</c>.
/// </summary>
public class ForFirstLine
{
    private readonly WorkshopScriptVersionReader _reader = new();

    [Test]
    [Arguments("// qmm-workshop-script: 3\nrun();", 3)]
    [Arguments("// qmm-workshop-script: 12\r\nrun();", 12)]
    [Arguments("//qmm-workshop-script:0", 0)]
    [Arguments("  //   qmm-workshop-script :  7  \n", 7)]
    [Arguments("﻿// qmm-workshop-script: 2\n", 2)]
    public async Task AVersionComment_GivesItsNumber(string script, int expected) =>
        await Assert.That(_reader.ReadVersion(script)).IsEqualTo(expected);

    [Test]
    [Arguments("run();\n// qmm-workshop-script: 3")]
    [Arguments("\n// qmm-workshop-script: 3")]
    [Arguments("// qmm-workshop-script: three\n")]
    [Arguments("// qmm-workshop-script: -1\n")]
    [Arguments("// qmm-workshop-script: 3 beta\n")]
    [Arguments("// qmm-workshop-script: 99999999999\n")]
    [Arguments("/* qmm-workshop-script: 3 */\n")]
    [Arguments("")]
    public async Task AnyOtherFirstLine_GivesNoVersion(string script) =>
        await Assert.That(_reader.ReadVersion(script)).IsNull();
}