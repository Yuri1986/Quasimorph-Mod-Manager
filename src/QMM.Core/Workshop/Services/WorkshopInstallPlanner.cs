using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Models;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Workshop.Services;

/// <summary>
/// <see cref="IWorkshopInstallPlanner" /> by <see cref="WorkshopItemLookup.Status" />.
/// </summary>
public sealed class WorkshopInstallPlanner : IWorkshopInstallPlanner
{
    /// <summary>
    /// The sentence for an item Steam doesn't return: "It isn't on the Workshop (...).".
    /// </summary>
    public static readonly string UnavailableSentence = Sentence(WorkshopItemLookup.UnavailableReason);

    /// <inheritdoc />
    public WorkshopInstallPlan Plan(ulong id, string title, WorkshopItemLookup? lookup, string missingReason)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(missingReason);

        return lookup switch
        {
            { InstallableDetails: { } details } =>
                new WorkshopInstallPlan(new WorkshopInstallRequest(id, title, details), null),
            { RejectionReason: { } reason } => new WorkshopInstallPlan(null, Sentence(reason)),
            _ => new WorkshopInstallPlan(null, missingReason),
        };
    }

    // The one place the reason after "It" becomes a sentence.
    private static string Sentence(string reason) => $"It {reason}.";
}