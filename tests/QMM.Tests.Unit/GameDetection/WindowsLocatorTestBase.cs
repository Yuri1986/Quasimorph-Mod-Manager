using QMM.Platform.Windows.GameDetection.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.GameDetection.Services;

namespace QMM.Tests.Unit.GameDetection;

/// <summary>
/// A Windows game locator over a fake registry and two fake fixed drives.
/// </summary>
public abstract class WindowsLocatorTestBase : LocatorTestBase
{
    protected const string Wow64Key = @"SOFTWARE\WOW6432Node\GOG.com\Games\1429058266";
    protected const string NativeKey = @"SOFTWARE\GOG.com\Games\1429058266";

    protected static readonly string DriveC = Path.Combine(Path.GetTempPath(), "qmm-unit", "drive-c");
    protected static readonly string DriveD = Path.Combine(Path.GetTempPath(), "qmm-unit", "drive-d");

    protected WindowsLocatorTestBase()
    {
        Location = new FixedAppDataLocation(Home) { PathComparison = StringComparison.OrdinalIgnoreCase };
    }

    protected FakeRegistryReader Registry { get; } = new();

    protected WindowsGameLocator CreateLocator() =>
        new(
            FileSystem,
            Location,
            Registry, new FakeDriveEnumerator(DriveC, DriveD), Environment, Logger<WindowsGameLocator>());
}