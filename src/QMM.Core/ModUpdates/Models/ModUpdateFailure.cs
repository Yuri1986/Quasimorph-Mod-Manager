namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// A mod that couldn't be updated.
/// </summary>
/// <param name="Title">The mod's title.</param>
/// <param name="Error">Why.</param>
public sealed record ModUpdateFailure(string Title, string Error);