using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Abstractions;

/// <summary>
/// Classifies a Workshop browser address by its URL only (spec "Workshop browser", page mode).
/// </summary>
public interface IWorkshopPageClassifier
{
    /// <summary>
    /// The page mode of <paramref name="uri" /> and the item ID in its <c>id=</c> parameter. Pages outside
    /// <c>steamcommunity.com</c> are <see cref="WorkshopPageMode.Other" /> without an ID.
    /// </summary>
    WorkshopPage Classify(Uri uri);
}