using QMM.Core.Installation.Models;

namespace QMM.Core.Installation.Abstractions;

/// <summary>
/// Asks what to do when a mod being installed has the same <c>UniqueModName</c> as another folder (install path step
/// 4). The app shows a dialog; tests answer from a script.
/// </summary>
public interface IDuplicateResolver
{
    /// <summary>
    /// Returns the user's choice for <paramref name="conflict" />.
    /// </summary>
    Task<DuplicateResolution> ResolveAsync(DuplicateConflict conflict, CancellationToken cancellationToken = default);
}