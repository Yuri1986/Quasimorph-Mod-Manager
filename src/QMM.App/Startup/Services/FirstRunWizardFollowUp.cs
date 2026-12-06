using QMM.App.Setup.Abstractions;
using QMM.App.Startup.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// <see cref="IFirstRunWizardFollowUp" /> that runs the startup steps that follow a finished wizard
/// (<see cref="IStartupCoordinator.RunAfterFirstRunWizardAsync" />), which log their own failures.
/// </summary>
public sealed class FirstRunWizardFollowUp : IFirstRunWizardFollowUp
{
    private readonly Func<IStartupCoordinator> _coordinator;

    /// <param name="coordinator">
    /// Creates the coordinator when the wizard has finished. A factory, because the coordinator's steps lead back to
    /// the wizard opener (library → guard → Settings window opener → wizard opener; startup sequence → first-run check
    /// → wizard opener), which needs this follow-up.
    /// </param>
    public FirstRunWizardFollowUp(Func<IStartupCoordinator> coordinator)
    {
        ArgumentNullException.ThrowIfNull(coordinator);
        _coordinator = coordinator;
    }

    /// <inheritdoc />
    public Task RunAsync(CancellationToken cancellationToken = default) =>
        _coordinator().RunAfterFirstRunWizardAsync(cancellationToken);
}