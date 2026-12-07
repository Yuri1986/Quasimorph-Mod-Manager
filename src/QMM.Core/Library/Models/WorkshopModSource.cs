using System.Globalization;
using System.Text.Json.Serialization;

namespace QMM.Core.Library.Models;

/// <summary>
/// A Steam Workshop item; updatable through the Steam Web API.
/// </summary>
/// <param name="WorkshopId">The Workshop ID.</param>
public sealed record WorkshopModSource(ulong WorkshopId) : ModSource
{
    /// <inheritdoc />
    public override bool IsUpdatable => true;

    /// <summary>
    /// Identifies the item in the download queue and in update progress: <c>workshop:&lt;id&gt;</c>.
    /// </summary>
    [JsonIgnore]
    public string Key => string.Create(CultureInfo.InvariantCulture, $"workshop:{WorkshopId}");
}