using QMM.Core.AppData.Abstractions;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Services;

/// <summary>
/// <see cref="IModDependencyChecker" />: compares <c>UniqueModName</c>s exactly, and folder names the way the OS
/// compares paths (<see cref="IAppDataLocation.PathComparison" />).
/// </summary>
public sealed class ModDependencyChecker : IModDependencyChecker
{
    private readonly StringComparer _folderComparer;

    public ModDependencyChecker(IAppDataLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        _folderComparer = StringComparer.FromComparison(location.PathComparison);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> FindMissing(
        ModManifest manifest,
        IReadOnlyList<InstalledMod> installedMods,
        IReadOnlyList<string> replacedFolders)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(installedMods);
        ArgumentNullException.ThrowIfNull(replacedFolders);
        var provided = installedMods
            .Where(mod => !replacedFolders.Contains(mod.Folder, _folderComparer))
            .Select(mod => mod.UniqueModName)
            .OfType<string>()
            .Append(manifest.UniqueModName)
            .ToHashSet(StringComparer.Ordinal);
        return [.. manifest.Dependencies.Where(dependency => !provided.Contains(dependency)).Distinct()];
    }
}