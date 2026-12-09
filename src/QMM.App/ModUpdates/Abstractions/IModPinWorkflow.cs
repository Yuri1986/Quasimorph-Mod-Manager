using QMM.Core.Library.Models;

namespace QMM.App.ModUpdates.Abstractions;

/// <summary>
/// The details panel's Pin and Unpin of a GitHub or Workshop mod (spec "From GitHub", "Mod updates" and "Library
/// view"): stores the choice, checks an unpinned mod for a newer version at once, and asks the library to scan again so the row shows the change. Errors
/// show in a dialog.
/// </summary>
public interface IModPinWorkflow
{
    /// <summary>
    /// Pins <paramref name="mod" /> to the release or copy it has installed: no update is offered until it is unpinned.
    /// </summary>
    Task PinAsync(InstalledMod mod, CancellationToken cancellationToken = default);

    /// <summary>
    /// Unpins <paramref name="mod" /> and checks its repository or Workshop item for a newer version, so the library shows
    /// "Update available" when there is one.
    /// </summary>
    Task UnpinAsync(InstalledMod mod, IProgress<string>? progress = null, CancellationToken cancellationToken = default);
}