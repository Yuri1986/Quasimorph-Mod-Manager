namespace QMM.Core.Workshop.Models;

/// <summary>
/// The item can't be installed.
/// </summary>
/// <param name="Reason">The full sentence shown, for example "It isn't a Quasimorph item.".</param>
public sealed record WorkshopInstallRejected(string Reason) : WorkshopInstallPlan;