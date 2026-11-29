using QMM.Platform.Linux.Shell.Services;
using QMM.Platform.MacOS.Shell.Services;
using QMM.Platform.Windows.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenCreatingOpenCommand;

public class ShouldUseTheOsOpener
{
    private const string Target = "https://example.com/";

    [Test]
    public async Task ExplorerOnWindows_WithoutTrustingItsExitCode()
    {
        var command = new WindowsShellOpenCommandFactory().Create(Target);

        await Assert.That(command.Request.FileName).IsEqualTo("explorer");
        await Assert.That(command.Request.Arguments).IsEquivalentTo([Target]);
        await Assert.That(command.ExitCodeIsReliable).IsFalse();
    }

    [Test]
    public async Task XdgOpenOnLinux()
    {
        var command = new LinuxShellOpenCommandFactory().Create(Target);

        await Assert.That(command.Request.FileName).IsEqualTo("xdg-open");
        await Assert.That(command.ExitCodeIsReliable).IsTrue();
    }

    [Test]
    public async Task OpenOnMacOS()
    {
        var command = new MacOSShellOpenCommandFactory().Create(Target);

        await Assert.That(command.Request.FileName).IsEqualTo("open");
        await Assert.That(command.ExitCodeIsReliable).IsTrue();
    }
}