using Microsoft.Extensions.Time.Testing;

using QMM.Core.Processes.Services;
using QMM.Core.Shell.Models;
using QMM.Core.Shell.Services;
using QMM.Platform.Linux.Shell.Services;
using QMM.Platform.Windows.Shell.Services;
using QMM.Tests.Common.Processes.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Shell;

/// <summary>
/// A <see cref="ShellLauncher" /> on a fake file system with a fake process starter.
/// </summary>
public abstract class ShellLauncherTestBase
{
    protected ShellLauncherTestBase()
    {
        Folder = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-shell", "mods");
        FileSystem.Directory.CreateDirectory(Folder);
    }

    protected FakeFileSystem FileSystem { get; } = new();

    protected FakeProcessStarter Starter { get; } = new();

    protected string Folder { get; }

    protected FakeTimeProvider Time { get; } = new();

    protected ShellLauncher Linux =>
        new(new LinuxShellOpenCommandFactory(), new EarlyExitWatcher(Starter, Time), FileSystem, ShellLauncherOptions.Default);

    protected ShellLauncher Windows =>
        new(new WindowsShellOpenCommandFactory(), new EarlyExitWatcher(Starter, Time), FileSystem, ShellLauncherOptions.Default);
}