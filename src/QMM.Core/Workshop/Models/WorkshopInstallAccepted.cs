namespace QMM.Core.Workshop.Models;

/// <summary>
/// Steam has the item for Quasimorph: it is installed through <paramref name="Request" />.
/// </summary>
/// <param name="Request">The install request.</param>
public sealed record WorkshopInstallAccepted(WorkshopInstallRequest Request) : WorkshopInstallPlan;