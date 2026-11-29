using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;

namespace QMM.Core.Installation.Abstractions;

/// <summary>
/// Finds a staged mod's root and reads its manifest (install path step 2).
/// </summary>
public interface IModRootLocator
{
    /// <summary>
    /// Returns <paramref name="sourceFolder" /> when it has <c>modmanifest.json</c>, otherwise its only subfolder
    /// with one (some authors wrap their upload in an extra folder). The file name matches case-insensitively.
    /// </summary>
    /// <exception cref="ModInstallException">No root was found, or its manifest isn't valid.</exception>
    Task<ModRoot> LocateAsync(string sourceFolder, CancellationToken cancellationToken = default);
}