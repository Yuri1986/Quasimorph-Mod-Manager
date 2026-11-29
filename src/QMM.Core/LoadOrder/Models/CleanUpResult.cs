using QMM.Core.Library.Models;

namespace QMM.Core.LoadOrder.Models;

/// <summary>
/// What "Clean up mod list" removed from <c>modprefs.json</c>.
/// </summary>
/// <param name="LoadOrder">The load order now in the file; <see langword="null" /> when the game data folder isn't set.</param>
/// <param name="Removed">The names removed from <c>Order</c> or <c>Disabled</c>, each once, in file order.</param>
public sealed record CleanUpResult(ModLoadOrder? LoadOrder, IReadOnlyList<string> Removed);