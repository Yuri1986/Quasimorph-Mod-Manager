namespace QMM.Core.Workshop.Models;

/// <summary>
/// What to do with one Workshop item after reading its details: <see cref="WorkshopInstallAccepted" /> (install it) or
/// <see cref="WorkshopInstallRejected" /> (report why it can't be installed).
/// </summary>
public abstract record WorkshopInstallPlan
{
    private protected WorkshopInstallPlan()
    {
    }
}