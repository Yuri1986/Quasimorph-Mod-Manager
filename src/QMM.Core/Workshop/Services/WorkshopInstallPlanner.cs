using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Models;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Workshop.Services;

/// <summary>
/// <see cref="IWorkshopInstallPlanner" /> by <see cref="WorkshopItemLookup.Status" />.
/// </summary>
public sealed class WorkshopInstallPlanner : IWorkshopInstallPlanner
{
    /// <inheritdoc />
    public WorkshopInstallPlan Plan(ulong id, string title, WorkshopItemLookup? lookup, string missingReason)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(missingReason);

        return lookup switch
        {
            { Status: WorkshopItemStatus.Ok, Details: { } details } =>
                new WorkshopInstallPlan(new WorkshopInstallRequest(id, title, details), null),
            { RejectionReason: { } reason } => new WorkshopInstallPlan(null, $"It {reason}."),
            _ => new WorkshopInstallPlan(null, missingReason),
        };
    }
}