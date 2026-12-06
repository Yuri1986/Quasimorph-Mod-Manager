using QMM.Core.Host.Abstractions;
using QMM.Tests.E2E.Support.Abstractions;
using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Makes the <see cref="ITestMachine" /> of the operating system the scenario runs on, so a shared scenario has no
/// per-OS code: <see cref="WindowsTestMachine" /> or <see cref="LinuxTestMachine" />.
/// </summary>
public sealed class TestMachineFactory
{
    private readonly ISystemEnvironment _environment;

    public TestMachineFactory(ISystemEnvironment environment)
    {
        _environment = environment;
    }

    /// <summary>
    /// Makes the machine.
    /// </summary>
    /// <param name="install">How QMM's auto-detection can find the fake install; <see cref="DetectableInstall.None" />
    /// for a fake install in a temp folder (on Linux still inside the Wine prefix, as Heroic would have it).</param>
    public ITestMachine Create(DetectableInstall install = DetectableInstall.None)
    {
        return OperatingSystem.IsWindows()
            ? new WindowsTestMachine(install, _environment)
            : OperatingSystem.IsLinux()
            ? (ITestMachine)new LinuxTestMachine(install, _environment)
            : throw new PlatformNotSupportedException("The E2E scenarios run on Windows and Linux (ADR 0009).");
    }

}