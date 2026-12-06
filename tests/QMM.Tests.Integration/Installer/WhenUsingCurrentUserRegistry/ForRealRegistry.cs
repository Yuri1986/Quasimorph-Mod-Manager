using System.Runtime.Versioning;

using Microsoft.Win32;

using QMM.Platform.Windows.Installer.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Integration.Installer.WhenUsingCurrentUserRegistry;

// Writes only below a key of its own under HKCU\Software\QMM-Tests and deletes it afterwards.
[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public class ForRealRegistry
{
    private readonly string _subKey = $@"Software\QMM-Tests\{Guid.NewGuid():N}";

    [After(Test)]
    public void DeleteTestKey() => Registry.CurrentUser.DeleteSubKeyTree(_subKey, throwOnMissingSubKey: false);

    [Test]
    public async Task AValueWrittenToAnExistingKey_IsReadBack()
    {
        Registry.CurrentUser.CreateSubKey(_subKey).Dispose();
        var registry = new WindowsCurrentUserRegistry();

        registry.SetString(_subKey, "DisplayVersion", "1.2.3-dev.4");

        await Assert.That(registry.GetString(_subKey, "DisplayVersion")).IsEqualTo("1.2.3-dev.4");
    }

    [Test]
    public async Task WritingToAMissingKey_Throws_AndCreatesNothing()
    {
        var registry = new WindowsCurrentUserRegistry();

        await Assert.That(() => registry.SetString(_subKey, "DisplayVersion", "1.0.0")).Throws<IOException>();
        await Assert.That(registry.GetString(_subKey, "DisplayVersion")).IsNull();
    }
}