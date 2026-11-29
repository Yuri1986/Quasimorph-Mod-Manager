using System.Runtime.Versioning;

using QMM.Platform.Windows.GameDetection.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Integration.GameDetection.WhenReadingWindowsRegistry;

// Reads well-known keys every Windows install has; nothing is written.
[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public class ForRealRegistry
{
    [Test]
    public async Task ExistingStringValue_IsReturned()
    {
        var value = new WindowsRegistryReader()
            .GetLocalMachineString(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "ProductName");

        await Assert.That(value).IsNotNull().And.IsNotEmpty();
    }

    [Test]
    public async Task MissingKey_ReturnsNull()
    {
        var value = new WindowsRegistryReader()
            .GetLocalMachineString(@"SOFTWARE\QMM-Tests\Missing-6f1d2c", "path");

        await Assert.That(value).IsNull();
    }

    [Test]
    public async Task NonStringValue_ReturnsNull()
    {
        var value = new WindowsRegistryReader()
            .GetLocalMachineString(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "InstallDate");

        await Assert.That(value).IsNull();
    }
}