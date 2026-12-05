namespace QMM.Core.WorkshopRequirements.Models;

/// <summary>
/// Settings for reading required items from Workshop pages. The defaults are the production values.
/// </summary>
public sealed record WorkshopRequirementsOptions
{
    /// <summary>
    /// The detail page of an item; <c>{0}</c> is the Workshop ID.
    /// </summary>
    public string DetailPageFormat { get; init; } = "https://steamcommunity.com/sharedfiles/filedetails/?id={0}";

    /// <summary>
    /// A desktop browser's User-Agent: Steam sends other clients a stripped page without the Required items.
    /// </summary>
    public string BrowserUserAgent { get; init; } =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    /// <summary>
    /// The wait between two page requests, so Steam doesn't answer "too many requests".
    /// </summary>
    public TimeSpan DelayBetweenPages { get; init; } = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// How long one page request may take.
    /// </summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(20);

    /// <summary>
    /// The most pages one check reads; the rest stay unknown (a big collection would otherwise take minutes).
    /// </summary>
    public int MaxPagesPerCheck { get; init; } = 40;
}