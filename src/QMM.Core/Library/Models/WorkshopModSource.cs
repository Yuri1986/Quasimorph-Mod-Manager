namespace QMM.Core.Library.Models;

/// <summary>
/// A Steam Workshop item; updatable through the Steam Web API.
/// </summary>
/// <param name="WorkshopId">The Workshop ID.</param>
public sealed record WorkshopModSource(ulong WorkshopId) : ModSource
{
    /// <inheritdoc />
    public override bool IsUpdatable => true;
}