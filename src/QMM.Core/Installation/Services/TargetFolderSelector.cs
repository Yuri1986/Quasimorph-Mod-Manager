using QMM.Core.AppData.Abstractions;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Services;

/// <summary>
/// <see cref="ITargetFolderSelector" />: tracked, then adopted, then new (install path step 3), which reinstalls in place
/// when the new folder's name holds the same mod. Folder names compare
/// the way the OS compares paths (<see cref="IAppDataLocation.PathComparison" />), like the keys of <c>state.json</c>.
/// A new folder's name is never one that another updatable source tracks, even for the same <c>UniqueModName</c>, and
/// never another case of an existing folder's name, so a mods folder on a case-insensitive file system under Linux
/// can't make it an existing folder.
/// </summary>
public sealed class TargetFolderSelector : ITargetFolderSelector
{
    private readonly IFolderNameSanitizer _sanitizer;
    private readonly StringComparison _folderComparison;

    public TargetFolderSelector(IFolderNameSanitizer sanitizer, IAppDataLocation location)
    {
        ArgumentNullException.ThrowIfNull(sanitizer);
        ArgumentNullException.ThrowIfNull(location);
        _sanitizer = sanitizer;
        _folderComparison = location.PathComparison;
    }

    /// <inheritdoc />
    public TargetFolder Select(
        IModSource source,
        ModManifest manifest,
        IReadOnlyList<InstalledMod> mods,
        IReadOnlyDictionary<string, ModStateEntry> state)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(state);

        var tracked = state.Values
            .Where(source.IsSameMod)
            .OrderBy(entry => entry.Folder, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.Folder, StringComparer.Ordinal)
            .FirstOrDefault();
        if (tracked is not null)
        {
            return new TargetFolder(tracked.Folder, TargetFolderReason.Tracked);
        }

        var untracked = mods.Where(mod => !state.ContainsKey(mod.Folder)).ToList();
        return untracked.FirstOrDefault(mod => source.IsOwnFolderName(mod.Folder)) is { } byName
            ? new TargetFolder(byName.Folder, TargetFolderReason.AdoptedByFolderName)
            : source.AdoptsByUniqueModName
            && untracked.FirstOrDefault(mod =>
                mod.Source is ManualModSource
                && string.Equals(mod.UniqueModName, manifest.UniqueModName, StringComparison.Ordinal)) is { } byManifest
            ? new TargetFolder(byManifest.Folder, TargetFolderReason.AdoptedByUniqueModName)
            : NewFolder(source, manifest, mods, state);
    }

    // A new folder's name that holds a mod already holds the same one (IsTakenByAnotherMod): it is reinstalled in place.
    private TargetFolder NewFolder(
        IModSource source,
        ModManifest manifest,
        IReadOnlyList<InstalledMod> mods,
        IReadOnlyDictionary<string, ModStateEntry> state)
    {
        var folder = NewFolderName(source, manifest, mods, state);
        return mods.Any(mod => string.Equals(mod.Folder, folder, _folderComparison))
            ? new TargetFolder(folder, TargetFolderReason.ReinstalledInPlace)
            : new TargetFolder(folder, TargetFolderReason.New);
    }

    private string NewFolderName(
        IModSource source,
        ModManifest manifest,
        IReadOnlyList<InstalledMod> mods,
        IReadOnlyDictionary<string, ModStateEntry> state)
    {
        var name = source.GetNewFolderName(manifest);
        if (string.IsNullOrWhiteSpace(name))
        {
            name = _sanitizer.Sanitize(manifest.UniqueModName);
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            name = "mod";
        }

        var candidate = name;
        for (var number = 2; IsTakenByAnotherMod(candidate, source, manifest, mods, state); number++)
        {
            candidate = source.GetNumberedFolderName(name, number);
        }

        return candidate;
    }

    private bool IsTakenByAnotherMod(
        string folder,
        IModSource source,
        ModManifest manifest,
        IReadOnlyList<InstalledMod> mods,
        IReadOnlyDictionary<string, ModStateEntry> state)
    {
        var existing = mods.FirstOrDefault(mod => string.Equals(mod.Folder, folder, _folderComparison));
        if (existing is null)
        {
            // Another case of an existing folder's name (only where the OS tells cases apart) counts as taken: it is
            // a different folder, so the mod would not be reinstalled in place. A state entry for a folder that is
            // gone belongs to another mod (this one wasn't tracked).
            return mods.Any(mod => string.Equals(mod.Folder, folder, StringComparison.OrdinalIgnoreCase))
                || state.ContainsKey(folder);
        }

        // The same mod in that folder is reinstalled in place, keeping its user files, unless that would take
        // automatic updates away: a source QMM can't update (an archive) over a folder it updates from the Workshop
        // or GitHub. Then the name counts as taken and the duplicate check asks.
        return !string.Equals(existing.UniqueModName, manifest.UniqueModName, StringComparison.Ordinal)
            || (!source.Source.IsUpdatable && state.TryGetValue(folder, out var entry) && entry.Source.IsUpdatable);
    }
}