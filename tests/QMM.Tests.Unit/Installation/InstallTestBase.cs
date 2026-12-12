using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Installation.Services;
using QMM.Tests.Common.Installation.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Installation;

/// <summary>
/// The real install pipeline on an in-memory file system.
/// </summary>
public abstract class InstallTestBase : IDisposable
{
    protected InstallTestBase()
    {
        Pipeline = new InstallPipeline(
            FileSystem,
            FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-install"),
            InstallerLog,
            new FakeLogger<InstallBookkeeper>(InstallerLog.Collector));
    }

    /// <summary>
    /// What the installer and its bookkeeping logged (one collector for both).
    /// </summary>
    protected FakeLogger<ModInstaller> InstallerLog { get; } = new();

    protected FakeFileSystem FileSystem { get; } = new();

    protected InstallPipeline Pipeline { get; }

    protected string ModPath(string folder) => FileSystem.Path.Combine(Pipeline.ModsFolder, folder);

    protected string ModFile(string folder, string file) => FileSystem.Path.Combine(Pipeline.ModsFolder, folder, file);

    /// <summary>
    /// Why the installer chose the target folder of its last install, as its "Installed" log entry gives it.
    /// </summary>
    protected string? LoggedTargetReason() =>
        InstallerLog.Collector.GetSnapshot()
            .Last(record => record.Message.StartsWith("Installed ", StringComparison.Ordinal))
            .GetStructuredStateValue("TargetReason");

    public void Dispose()
    {
        Pipeline.Dispose();
        GC.SuppressFinalize(this);
    }
}