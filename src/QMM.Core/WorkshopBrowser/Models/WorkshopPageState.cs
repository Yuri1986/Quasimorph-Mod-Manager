namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// What the page script shows on its badges (spec "In-page badges", C# → JS).
/// </summary>
/// <param name="Installed">The Workshop IDs in the mods folder.</param>
/// <param name="Queued">The Workshop IDs in the download queue.</param>
public sealed record WorkshopPageState(IReadOnlyCollection<ulong> Installed, IReadOnlyCollection<ulong> Queued);