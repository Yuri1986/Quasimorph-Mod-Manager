namespace QMM.Core.Workshop.Models;

/// <summary>
/// What to do with one Workshop item after reading its details: install it through <paramref name="Request" />, or
/// report <paramref name="Reason" /> why it can't be installed. Exactly one of the two is set.
/// </summary>
/// <param name="Request">The install request, when Steam has the item for Quasimorph.</param>
/// <param name="Reason">The full sentence shown when it can't be installed, for example "It isn't a Quasimorph item.".</param>
public sealed record WorkshopInstallPlan(WorkshopInstallRequest? Request, string? Reason);