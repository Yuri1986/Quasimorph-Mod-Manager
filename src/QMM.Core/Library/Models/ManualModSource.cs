namespace QMM.Core.Library.Models;

/// <summary>
/// A folder QMM found but didn't install, with no Workshop ID in its name; not updatable.
/// </summary>
public sealed record ManualModSource : ModSource;