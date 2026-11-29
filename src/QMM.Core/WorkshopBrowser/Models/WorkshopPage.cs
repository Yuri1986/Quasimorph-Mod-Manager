namespace QMM.Core.WorkshopBrowser.Models;

/// <summary>
/// A page shown in the Workshop browser, classified by its URL.
/// </summary>
/// <param name="Mode">The kind of page.</param>
/// <param name="ItemId">The Workshop ID from the URL's <c>id=</c> parameter, or <see langword="null" /> when it has
/// none (the toolbar's "Add to queue" is then disabled).</param>
public sealed record WorkshopPage(WorkshopPageMode Mode, ulong? ItemId);