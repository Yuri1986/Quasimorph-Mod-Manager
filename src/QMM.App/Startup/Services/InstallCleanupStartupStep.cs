using QMM.App.Installation.Abstractions;
using QMM.App.Startup.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// The startup step that cleans up interrupted installs (<see cref="IStartupInstallCleanup" />). The file work runs on
/// a pool thread; the step completes when it is done, so its failures reach the coordinator.
/// </summary>
public sealed class InstallCleanupStartupStep : IStartupStep
{
    private readonly IStartupInstallCleanup _cleanup;

    public InstallCleanupStartupStep(IStartupInstallCleanup cleanup)
    {
        ArgumentNullException.ThrowIfNull(cleanup);
        _cleanup = cleanup;
    }

    /// <inheritdoc />
    public string Name => "install clean-up";

    /// <inheritdoc />
    public bool RunsAfterFirstRunWizard => false;

    /// <inheritdoc />
    public Task RunAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => _cleanup.RunAsync(cancellationToken), cancellationToken);
}