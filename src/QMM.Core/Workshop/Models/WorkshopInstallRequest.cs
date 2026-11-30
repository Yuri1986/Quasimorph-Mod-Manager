using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.Workshop.Models;

/// <summary>
/// One Workshop item to download and install.
/// </summary>
/// <param name="Id">The Workshop ID.</param>
/// <param name="Title">The title to report, used when <paramref name="Details" /> has none.</param>
/// <param name="Details">The item's details from the answer whose <c>time_updated</c> becomes the baseline, or
/// <see langword="null" /> when the details call failed (the folder is then named <c>"&lt;id&gt;"</c> and the baseline
/// is unknown).</param>
public sealed record WorkshopInstallRequest(ulong Id, string Title, WorkshopItemDetails? Details);