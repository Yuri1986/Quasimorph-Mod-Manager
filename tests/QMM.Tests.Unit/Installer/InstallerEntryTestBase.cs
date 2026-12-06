using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.Installer.Models;
using QMM.Core.Installer.Services;
using QMM.Core.Versioning.Abstractions;
using QMM.Tests.Common.Installer.Services;

namespace QMM.Tests.Unit.Installer;

public abstract class InstallerEntryTestBase
{
    protected const string Key = InstallerEntryVersionSync.UninstallKey;
    protected const string RunningVersion = "1.2.3-dev.4";

    protected static readonly string InstallFolder = Path.Combine(Path.GetTempPath(), "qmm-unit", "Quasimorph Mod Manager");

    protected FakeCurrentUserRegistry Registry { get; } = new();

    protected FakeLogger<InstallerEntryVersionSync> Logger { get; } = new();

    protected InstallerEntryVersionSync CreateSync(string? executableFolder = null)
    {
        var version = Substitute.For<IVersionProvider>();
        version.InformationalVersion.Returns(RunningVersion);
        var folder = new ApplicationFolder(executableFolder ?? Path.Combine(InstallFolder, "current") + Path.DirectorySeparatorChar);
        return new InstallerEntryVersionSync(new InstalledCopy(Registry, folder), Registry, version, Logger);
    }
}